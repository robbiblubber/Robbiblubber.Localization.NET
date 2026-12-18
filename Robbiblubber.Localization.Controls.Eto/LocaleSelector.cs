namespace Robbiblubber.Localization.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls;
using Robbiblubber.Spellbook.Controls.Themes;

using SpellbookListItem = Robbiblubber.Spellbook.Controls.IListItem;
using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This control lets the user select a locale.</summary>
/// <remarks><para>In the <see cref="LocaleSelectorStyle.DROPDOWN"/> style, a themed drop-down list shows the available locales
///          with their icons and names. In the <see cref="LocaleSelectorStyle.BUTTON"/> style, a button shows the icon of the
///          selected locale and opens a menu with the locales; the <see cref="LocaleSelectorStyle.ARROW_BUTTON"/> style adds a
///          drop-down arrow to the button, the <see cref="LocaleSelectorStyle.DROPDOWN_BUTTON"/> style a box with a drop-down
///          arrow. The button is operated with the mouse or the keyboard (Space, Enter, Down, F4).</para>
///          <para>The list and the menu show the icons with 16, the button with 20 logical pixels. The icons have a frame for each
///          display scale (see <see cref="LocaleImageExtensions.CreateIcon(Locale, int)"/>), so icons of 16 × 16 and 32 × 32
///          pixels look sharp at any display scaling.</para>
///          <para>The colors are defined by the color table <see cref="Colors"/>: a theme and optional overrides of single colors.
///          Without a theme of its own, the selector uses the theme applied to its window
///          (<see cref="ThemeManager.Apply(Control, Theme?)"/>) or the theme of the application.</para>
///          <para>If <see cref="AutoApply"/> is set, the selected locale becomes the current locale, and the selector follows the
///          current locale when it is changed elsewhere. The list is updated when the locales are reloaded. If the selected
///          locale is no longer available after a reload, it stays selected and remains in the list until another locale is
///          selected.</para>
///          <para>The drop-down style is 160 logical pixels wide unless a width is set; the button styles have a fixed size.</para></remarks>
public partial class LocaleSelector: Panel, IThemedControl
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Default width in logical pixels.</summary>
	private const int _DEFAULT_WIDTH = 160;

	/// <summary>Button size in logical pixels.</summary>
	private const int _BUTTON_SIZE = 26;

	/// <summary>Button image size in logical pixels.</summary>
	private const int _BUTTON_IMAGE_SIZE = 20;

	/// <summary>Size of the images in the drop-down list and the menu in logical pixels.</summary>
	private const int _ITEM_IMAGE_SIZE = 16;

	/// <summary>Default text displayed when there are no locales.</summary>
	private const string _DEFAULT_EMPTY_TEXT = "No locales";



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Style.</summary>
	private LocaleSelectorStyle _Style = LocaleSelectorStyle.DROPDOWN;

	/// <summary>Drop-down list, NULL in the button styles.</summary>
	private ThemedComboBox? _Combo = null;

	/// <summary>Button, NULL in the drop-down style.</summary>
	private _SelectorButton? _Button = null;

	/// <summary>Button menu, NULL if it is not open.</summary>
	private ContextMenu? _Menu = null;

	/// <summary>Color table.</summary>
	private readonly LocaleSelectorColors _Colors = new();

	/// <summary>Displayed locales: the available locales and, if it is not available, the selected locale.</summary>
	private Locale[] _Locales = Array.Empty<Locale>();

	/// <summary>Icons of the displayed locales for the list and the menu, NULL for locales without a valid icon.</summary>
	private Icon?[] _Icons = Array.Empty<Icon?>();

	/// <summary>Selected locale.</summary>
	private Locale? _Selected = null;

	/// <summary>Determines if the selected locale is applied as current locale.</summary>
	private bool _AutoApply = true;

	/// <summary>Text displayed when there are no locales.</summary>
	private string _EmptyText = _DEFAULT_EMPTY_TEXT;

	/// <summary>Determines if the locales have been loaded.</summary>
	private bool _Filled = false;

	/// <summary>Determines if the elements are being filled.</summary>
	private bool _Filling = false;

	/// <summary>Disposed flag.</summary>
	private bool _Disposed = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public LocaleSelector(): base()
	{
		_Colors.Changed += _Colors_Changed;
		_CreateElements();
		Locale.LocaleChanged += _Locale_LocaleChanged;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Loads an image from the resources of this assembly.</summary>
	/// <param name="name">Resource file name.</param>
	/// <returns>Returns a new bitmap.</returns>
	private static Bitmap _LoadImage(string name)
	{
		using Stream? s = typeof(LocaleSelector).Assembly.GetManifestResourceStream("Robbiblubber.Localization.Controls.Resources." + name);
		return ((s is null) ? new Bitmap(16, 16, PixelFormat.Format32bppRgba) : new Bitmap(s));
	}


	/// <summary>Creates the icon for a locale.</summary>
	/// <param name="locale">Locale, NULL for the placeholder.</param>
	/// <param name="size">Size in logical pixels.</param>
	/// <param name="placeholder">Resource file name of the placeholder image.</param>
	/// <returns>Returns the icon.</returns>
	private static Icon _CreateIcon(Locale? locale, int size, string placeholder)
	{
		if(locale?.CreateIcon(size) is Icon rval) { return rval; }

		using Bitmap source = _LoadImage(placeholder);
		return LocaleImageExtensions._CreateIcon(size, source)!;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the elements for the current style.</summary>
	private void _CreateElements()
	{
		if(_Combo is not null)
		{
			_Combo.SelectionChangeCommitted -= _Combo_SelectionChangeCommitted;
			_Combo.Dispose();
			_Combo = null;
		}

		if(_Button is not null)
		{
			_Button.Click -= _Button_Click;
			_Button.Dispose();
			_Button = null;
		}

		if(_Style == LocaleSelectorStyle.DROPDOWN)
		{
			_Combo = new ThemedComboBox() { DropDownStyle = ThemedComboBoxStyle.LIST };
			_Colors._ApplyTo(_Combo.Colors);
			_Combo.SelectionChangeCommitted += _Combo_SelectionChangeCommitted;
			Content = _Combo;
			Size = new Size(_DEFAULT_WIDTH, -1);
		}
		else
		{
			_Button = new _SelectorButton(this, _Style);
			_Button.Click += _Button_Click;
			Content = _Button;

			Size size = _Button._GetSize();
			Size = size;
			_Button.Size = size;
		}

		if(_Filled || Loaded) { _Fill(true); }
	}


	/// <summary>Loads the locales and fills the elements.</summary>
	/// <param name="force">Determines if the elements are rebuilt even if the locales have not changed.</param>
	/// <remarks>Raises <see cref="SelectedLocaleChanged"/> if the selected locale changes, but not when the locales are loaded
	///          for the first time.</remarks>
	private void _Fill(bool force)
	{
		if(_Disposed) { return; }

		bool first = !_Filled;
		Locale? previous = _Selected;

		Locale[] locales = Locale.Locales.ToArray();
		Locale? wanted = ((_AutoApply || (_Selected is null)) ? Locale.Current : _Selected);
		_Selected = ((wanted is null) ? null : (locales.FirstOrDefault(m => m == wanted) ?? wanted));
		_Filled = true;

		if((_Selected is not null) && !locales.Contains(_Selected)) { locales = [.. locales, _Selected]; }

		if(force || !locales.SequenceEqual(_Locales, ReferenceEqualityComparer.Instance))
		{
			_Locales = locales;
			_Icons = locales.Select(m => m.CreateIcon(_ITEM_IMAGE_SIZE)).ToArray();

			_Filling = true;
			try
			{
				if(_Combo is not null) { _FillCombo(); }
			}
			finally { _Filling = false; }
		}

		_ShowSelection();
		if(!first && (previous != _Selected)) { _OnSelectedLocaleChanged(EventArgs.Empty); }
	}


	/// <summary>Fills the drop-down list.</summary>
	private void _FillCombo()
	{
		List<object> items = new();
		for(int i = 0; i < _Locales.Length; i++) { items.Add(new _LocaleItem(_Locales[i].Name, _Icons[i] ?? _CreateIcon(null, _ITEM_IMAGE_SIZE, "sunk.png"), _Locales[i])); }
		if(items.Count == 0) { items.Add(new _LocaleItem(_EmptyText, _CreateIcon(null, _ITEM_IMAGE_SIZE, "sunk.png"), null)); }

		_Combo!.Items.Clear();
		foreach(object i in items) { _Combo.Items.Add(i); }
	}


	/// <summary>Creates the button menu.</summary>
	/// <returns>Returns the menu.</returns>
	private ContextMenu _CreateMenu()
	{
		ContextMenu rval = new();
		for(int i = 0; i < _Locales.Length; i++)
		{
			Locale locale = _Locales[i];
			ButtonMenuItem item = new((m, n) => _Select(locale))
			{
				Text = (((locale == _Selected) ? "• " : string.Empty) + locale.Name.Replace("&", "&&")),
				Image = (_Icons[i] ?? _CreateIcon(null, _ITEM_IMAGE_SIZE, "sunk.png"))
			};
			rval.Items.Add(item);
		}

		return rval;
	}


	/// <summary>Shows the selected locale.</summary>
	private void _ShowSelection()
	{
		_Filling = true;
		try
		{
			if(_Combo is not null)
			{
				int index = ((_Selected is null) ? -1 : Array.IndexOf(_Locales, _Selected));
				if((_Locales.Length == 0) && (_Combo.Items.Count > 0)) { index = 0; }
				if(_Combo.SelectedIndex != index) { _Combo.SelectedIndex = index; }
			}

			if(_Button is not null)
			{
				_Button._Icon = _CreateIcon(_Selected, _BUTTON_IMAGE_SIZE, "lunk.png");

				string text = (_Selected?.Name ?? ((_Locales.Length == 0) ? _EmptyText : string.Empty));
				Accessibility.SetName(_Button, text);
				_Button.ToolTip = text;
			}
		}
		finally { _Filling = false; }
	}


	/// <summary>Selects a locale.</summary>
	/// <param name="value">Locale.</param>
	private void _Select(Locale? value)
	{
		if(value == _Selected) { return; }

		_Selected = value;
		_ShowSelection();
		_OnSelectedLocaleChanged(EventArgs.Empty);

		if(_AutoApply && (value is not null)) { Locale.Current = value; }

		if(_Locales.Any(m => (m != value) && !Locale.Locales.Contains(m)))
		{
			Application.Instance?.AsyncInvoke(() => { if(!_Disposed) { _Fill(false); } });
		}
	}


	/// <summary>Loads the locales if they have not been loaded yet.</summary>
	private void _EnsureFilled()
	{
		if(!_Filled) { _Fill(true); }
	}


	/// <summary>Opens the button menu.</summary>
	private void _OpenMenu()
	{
		if((_Button is null) || (_Menu is not null) || (_Locales.Length == 0)) { return; }

		_Menu = _CreateMenu();
		_Menu.Closed += _Menu_Closed;
		ThemeManager.Apply(_Menu, this);

		_Button._Pressed = true;
		_Menu.Show(_Button, new PointF(0f, _Button.Height));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="SelectedLocaleChanged"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnSelectedLocaleChanged(EventArgs e)
	{
		SelectedLocaleChanged?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs when the selected locale has changed.</summary>
	public event EventHandler? SelectedLocaleChanged;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the display style: a drop-down list, or a button with or without a drop-down arrow that opens a
	///          menu.</summary>
	/// <remarks>The property is the <c>Style</c> property of the Windows Forms control; <see cref="Eto.Widget.Style"/> is the
	///          style of Eto.Forms.</remarks>
	public LocaleSelectorStyle DisplayStyle
	{
		get { return _Style; }
		set
		{
			if(value == _Style) { return; }

			_Style = value;
			_CreateElements();
		}
	}


	/// <summary>Gets the color table.</summary>
	/// <remarks>The table defines a theme and optional overrides of single colors. The
	///          <see cref="LocaleSelectorStyle.BUTTON"/> and <see cref="LocaleSelectorStyle.ARROW_BUTTON"/> styles draw their
	///          background with the background of the selector or its parent and use the table for the hot, pressed and focus
	///          states and the arrow.</remarks>
	public LocaleSelectorColors Colors
	{
		get { return _Colors; }
	}


	/// <summary>Gets or sets if the selected locale is applied as current locale.</summary>
	/// <remarks>If set, selecting a locale sets <see cref="Locale.Current"/>, and the selector follows the current locale when it
	///          is changed elsewhere.</remarks>
	public bool AutoApply
	{
		get { return _AutoApply; }
		set { _AutoApply = value; }
	}


	/// <summary>Gets or sets the text displayed when there are no locales.</summary>
	public string EmptyText
	{
		get { return _EmptyText; }
		set
		{
			if((value ?? string.Empty) == _EmptyText) { return; }

			_EmptyText = (value ?? string.Empty);
			if(_Filled) { _Fill(true); }
		}
	}


	/// <summary>Gets or sets the selected locale.</summary>
	/// <remarks>If <see cref="AutoApply"/> is set, setting a locale also sets <see cref="Locale.Current"/>.</remarks>
	public Locale? SelectedLocale
	{
		get
		{
			_EnsureFilled();
			return _Selected;
		}
		set
		{
			_EnsureFilled();
			_Select((value is null) ? null : (_Locales.FirstOrDefault(m => m == value) ?? value));
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the Changed event of the color table.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Colors_Changed(object? sender, EventArgs e)
	{
		if(_Combo is not null) { _Colors._ApplyTo(_Combo.Colors); }
		_Button?.Invalidate();
	}


	/// <summary>Handles the LocaleChanged event of <see cref="Locale"/>.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The event may be raised on any thread; the update is marshaled to the user interface thread.</remarks>
	private void _Locale_LocaleChanged(object? sender, EventArgs e)
	{
		if(_Disposed || (Application.Instance is not Application application)) { return; }

		if(application.IsUIThread)
		{
			if(_Filled || Loaded) { _Fill(false); }
		}
		else { application.AsyncInvoke(() => { if(!_Disposed && (_Filled || Loaded)) { _Fill(false); } }); }
	}


	/// <summary>Handles the SelectionChangeCommitted event of the drop-down list.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Combo_SelectionChangeCommitted(object? sender, EventArgs e)
	{
		if(!_Filling && (_Combo?.SelectedItem is _LocaleItem { Locale: not null } item)) { _Select(item.Locale); }
	}


	/// <summary>Handles the Click event of the button.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Button_Click(object? sender, EventArgs e)
	{
		_OpenMenu();
	}


	/// <summary>Handles the Closed event of the menu.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The menu is disposed after the click on an item has been handled.</remarks>
	private void _Menu_Closed(object? sender, EventArgs e)
	{
		if(_Button is not null) { _Button._Pressed = false; }
		if(sender is not ContextMenu menu) { return; }

		menu.Closed -= _Menu_Closed;
		Application.Instance?.AsyncInvoke(() =>
		{
			if(_Menu == menu) { _Menu = null; }
			menu.Dispose();
		});
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IThemedControl                                                                                       //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the color table of the control.</summary>
	ControlColorTable IThemedControl.ThemeColors
	{
		get { return _Colors; }
	}


	/// <summary>Gets if the theme applies to the child controls.</summary>
	bool IThemedControl.ThemesChildren
	{
		get { return false; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Control                                                                                               //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnPreLoad(EventArgs e)
	{
		base.OnPreLoad(e);
		if(!_Filled) { _Fill(true); }
	}


	/// <inheritdoc/>
	protected override void Dispose(bool disposing)
	{
		if(disposing && !_Disposed)
		{
			_Disposed = true;
			Locale.LocaleChanged -= _Locale_LocaleChanged;
			_Colors.Changed -= _Colors_Changed;
		}

		base.Dispose(disposing);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _LocaleItem                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements the drop-down list item of a locale.</summary>
	private sealed class _LocaleItem: SpellbookListItem
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="text">Text.</param>
		/// <param name="image">Image.</param>
		/// <param name="locale">Locale, NULL for a placeholder.</param>
		public _LocaleItem(string text, Image image, Locale? locale)
		{
			Text = text;
			Image = image;
			Locale = locale;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public properties                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the locale, NULL for a placeholder.</summary>
		public Locale? Locale
		{
			get;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [interface] IListItem (Spellbook)                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <inheritdoc/>
		public string Text
		{
			get;
		}


		/// <inheritdoc/>
		public string? FilterText
		{
			get { return null; }
		}


		/// <inheritdoc/>
		public string? SortText
		{
			get { return null; }
		}


		/// <inheritdoc/>
		public string? Detail
		{
			get { return null; }
		}


		/// <inheritdoc/>
		public string? Description
		{
			get { return null; }
		}


		/// <inheritdoc/>
		public string? Category
		{
			get { return null; }
		}


		/// <inheritdoc/>
		public Image? Image
		{
			get;
		}


		/// <inheritdoc/>
		public string? ImageKey
		{
			get { return null; }
		}


		/// <inheritdoc/>
		public FontStyle FontStyle
		{
			get { return FontStyle.None; }
		}


		/// <inheritdoc/>
		public Color? ForeColor
		{
			get { return null; }
		}


		/// <inheritdoc/>
		public object? Tag
		{
			get { return Locale; }
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// [override] object                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Returns a string representation of this instance.</summary>
		/// <returns>Returns the text.</returns>
		public override string ToString()
		{
			return Text;
		}
	}
}
