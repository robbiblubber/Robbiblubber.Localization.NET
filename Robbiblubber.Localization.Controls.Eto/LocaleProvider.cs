namespace Robbiblubber.Localization.Controls;

using System.Reflection;
using System.Runtime.CompilerServices;

using Eto;
using Eto.Forms;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class attaches locale symbols to the controls and other objects of a window or panel and localizes their texts.</summary>
/// <remarks><para>The provider is the Eto.Forms counterpart of the Windows Forms component: the extender properties are methods
///          (<see cref="SetLocaleSymbol(object, string?)"/>, <see cref="SetToolTipLocaleSymbol(object, string?)"/>,
///          <see cref="SetAccessibleNameLocaleSymbol(Control, string?)"/>, <see cref="SetAccessibleDescriptionLocaleSymbol(Control, string?)"/>),
///          and the provider is bound to a window or panel instead of a container.</para>
///          <para>Texts are localized for controls with a <c>Text</c> property, windows (<see cref="Window.Title"/>), menu items, tool
///          items, grid columns (<see cref="GridColumn.HeaderText"/>) and commands (<see cref="Command.MenuText"/> and
///          <see cref="Command.ToolBarText"/>); other types are added with <see cref="RegisterText{T}(Func{T, string?}, Action{T, string?})"/>.
///          Panes of a <see cref="Spellbook.Controls.Docking.DockPanel"/> are localized through the title of their form.</para>
///          <para>The text an object has when it is localized for the first time is its default text: it is displayed if the symbol is
///          not defined. Setting an empty symbol restores the default text and releases the object. Symbols set after the first
///          localization are applied immediately.</para>
///          <para>The provider localizes when the window or panel is loaded (<see cref="Control.PreLoad"/>), and when the current locale
///          changes, if <see cref="AutoUpdate"/> is set. With <see cref="LocalizeItems"/> set, localizable items of the controls in the
///          window or panel are localized as well, and controls implementing <see cref="ILocalizable"/> are localized. With
///          <see cref="ApplyRightToLeft"/> set, the window or panel takes the reading direction of the locale.</para>
///          <para>The provider holds the objects weakly. A provider bound to a window is disposed when the window is closed.</para>
///          <code>LocaleProvider provider = new(this);
/// provider.SetLocaleSymbol(this, "sample:title");
/// provider.SetLocaleSymbol(_ButtonSend, "sample:button.send");
/// provider.SetToolTipLocaleSymbol(_ButtonSend, "sample:button.send.tip");</code></remarks>
public partial class LocaleProvider: IDisposable, ILocalizable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Registered text accessors by type.</summary>
	private static readonly Dictionary<Type, (Func<object, string?> Get, Action<object, string?> Set)> _Texts = new();

	/// <summary>Providers that are not disposed.</summary>
	private static readonly List<WeakReference<LocaleProvider>> _Providers = new();



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Entries by object.</summary>
	private readonly ConditionalWeakTable<object, _Entry> _Entries = new();

	/// <summary>Window or panel, NULL if the provider is not bound.</summary>
	private readonly Control? _Root = null;

	/// <summary>Determines if the objects have been localized at least once.</summary>
	private bool _HasLocalized = false;

	/// <summary>Determines if the provider is localizing.</summary>
	private bool _Localizing = false;

	/// <summary>Determines if the provider has set the window or panel to right-to-left.</summary>
	private bool _DirectionApplied = false;

	/// <summary>Determines if the reading direction of the locale is applied.</summary>
	private bool _ApplyRightToLeft = true;

	/// <summary>Disposed flag.</summary>
	private bool _Disposed = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Initializes the class.</summary>
	static LocaleProvider()
	{
		RegisterText<Window>(m => m.Title, (m, v) => m.Title = v);
		RegisterText<MenuItem>(m => m.Text, (m, v) => m.Text = v);
		RegisterText<ToolItem>(m => m.Text, (m, v) => m.Text = v);
		RegisterText<GridColumn>(m => m.HeaderText, (m, v) => m.HeaderText = v);
		RegisterText<Command>(m => m.MenuText, (m, v) => { m.MenuText = v; m.ToolBarText = v; });

		Locale.LocaleChanged += _Locale_LocaleChanged;
	}


	/// <summary>Creates a provider that is not bound to a window; it localizes when <see cref="Localize"/> is called and when the
	///          current locale changes.</summary>
	public LocaleProvider()
	{
		lock(_Providers) { _Providers.Add(new WeakReference<LocaleProvider>(this)); }
	}


	/// <summary>Creates a provider for a window or panel.</summary>
	/// <param name="root">Window or panel whose texts are localized. The provider localizes when it is loaded; a window disposes
	///                    the provider when it is closed.</param>
	/// <exception cref="ArgumentNullException">Thrown when the window or panel is NULL.</exception>
	public LocaleProvider(Control root): this()
	{
		_Root = root ?? throw new ArgumentNullException(nameof(root));
		_Root.PreLoad += _Root_PreLoad;
		if(_Root is Window window) { window.Closed += _Window_Closed; }

		if(_Root.Loaded) { Localize(); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Localizes all providers that update automatically.</summary>
	private static void _UpdateAll()
	{
		List<LocaleProvider> providers = new();
		lock(_Providers)
		{
			_Providers.RemoveAll(m => !m.TryGetTarget(out LocaleProvider? p) || p._Disposed);
			foreach(WeakReference<LocaleProvider> i in _Providers) { if(i.TryGetTarget(out LocaleProvider? p)) { providers.Add(p); } }
		}

		foreach(LocaleProvider i in providers.Where(m => m.AutoUpdate)) { i.Localize(); }
	}


	/// <summary>Gets the text accessor for an object.</summary>
	/// <param name="target">Object.</param>
	/// <returns>Returns the getter and setter, NULL if the object has no text.</returns>
	/// <remarks>Registered types win; otherwise a public string property <c>Text</c> that can be read and written is used.</remarks>
	private static (Func<object, string?> Get, Action<object, string?> Set)? _GetTextAccessor(object target)
	{
		lock(_Texts)
		{
			for(Type? i = target.GetType(); i is not null; i = i.BaseType)
			{
				if(_Texts.TryGetValue(i, out (Func<object, string?> Get, Action<object, string?> Set) rval)) { return rval; }
			}
		}

		PropertyInfo? property = _GetStringProperty(target, "Text");
		return ((property is null) ? null : (m => (string?) property.GetValue(m), (m, v) => property.SetValue(m, v)));
	}


	/// <summary>Gets a public string property of an object that can be read and written.</summary>
	/// <param name="target">Object.</param>
	/// <param name="name">Property name.</param>
	/// <returns>Returns the property, NULL if the object has no such property.</returns>
	private static PropertyInfo? _GetStringProperty(object target, string name)
	{
		return target.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
					 .FirstOrDefault(m => (m.Name == name) && (m.PropertyType == typeof(string)) && m.CanRead && m.CanWrite && (m.GetIndexParameters().Length == 0));
	}


	/// <summary>Returns if an object supports a value kind.</summary>
	/// <param name="target">Object.</param>
	/// <param name="kind">Value kind.</param>
	/// <returns>Returns TRUE if the value can be localized, otherwise returns FALSE.</returns>
	private static bool _Supports(object target, _Kind kind)
	{
		return kind switch
		{
			_Kind.TEXT => (_GetTextAccessor(target) is not null),
			_Kind.TOOL_TIP => (_GetStringProperty(target, "ToolTip") is not null),
			_ => (target is Control)
		};
	}


	/// <summary>Gets a localized value of an object.</summary>
	/// <param name="target">Object.</param>
	/// <param name="kind">Value kind.</param>
	/// <returns>Returns the value.</returns>
	private static string? _GetValue(object target, _Kind kind)
	{
		return kind switch
		{
			_Kind.TEXT => _GetTextAccessor(target)?.Get(target),
			_Kind.TOOL_TIP => (string?) _GetStringProperty(target, "ToolTip")?.GetValue(target),
			_Kind.ACCESSIBLE_NAME => ((target is Control control) ? Accessibility.GetName(control) : null),
			_Kind.ACCESSIBLE_DESCRIPTION => ((target is Control control) ? Accessibility.GetDescription(control) : null),
			_ => null
		};
	}


	/// <summary>Sets a localized value of an object.</summary>
	/// <param name="target">Object.</param>
	/// <param name="kind">Value kind.</param>
	/// <param name="value">Value.</param>
	private static void _SetValue(object target, _Kind kind, string? value)
	{
		switch(kind)
		{
			case _Kind.TEXT: _GetTextAccessor(target)?.Set(target, value); break;
			case _Kind.TOOL_TIP: _GetStringProperty(target, "ToolTip")?.SetValue(target, value); break;
			case _Kind.ACCESSIBLE_NAME: if(target is Control name) { Accessibility.SetName(name, value); } break;
			case _Kind.ACCESSIBLE_DESCRIPTION: if(target is Control description) { Accessibility.SetDescription(description, value); } break;
		}
	}


	/// <summary>Localizes a value of an object.</summary>
	/// <param name="target">Object.</param>
	/// <param name="kind">Value kind.</param>
	/// <param name="slot">Slot.</param>
	private static void _Localize(object target, _Kind kind, _Slot slot)
	{
		if(slot.Symbol.Length == 0) { return; }

		if(!slot.Captured)
		{
			slot.DefaultText = _GetValue(target, kind);
			slot.Captured = true;
		}

		string text = Locale.LookUp(slot.Symbol, slot.DefaultText);
		if(_GetValue(target, kind) != text) { _SetValue(target, kind, text); }
	}


	/// <summary>Localizes the items of a control.</summary>
	/// <param name="control">Control.</param>
	private static void _LocalizeItems(Control control)
	{
		switch(control)
		{
			case ILocalizable m: m.Localize(); break;
			case ThemedComboBox m: m.Localize(); break;
			case ThemedTreeView m: m.Localize(); break;
			case ListControl m: m.Localize(); break;
			case GridView m: m.Localize(); break;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the symbol of an object.</summary>
	/// <param name="target">Object.</param>
	/// <param name="kind">Value kind.</param>
	/// <returns>Returns the symbol, an empty string if no symbol is set.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the object is NULL.</exception>
	private string _GetSymbol(object target, _Kind kind)
	{
		ArgumentNullException.ThrowIfNull(target);
		return (_Entries.TryGetValue(target, out _Entry? e) ? e[kind].Symbol : string.Empty);
	}


	/// <summary>Sets the symbol of an object.</summary>
	/// <param name="target">Object.</param>
	/// <param name="kind">Value kind.</param>
	/// <param name="value">Symbol, NULL or empty to remove the symbol.</param>
	/// <exception cref="ArgumentNullException">Thrown when the object is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the object does not have the localized value.</exception>
	private void _SetSymbol(object target, _Kind kind, string? value)
	{
		ArgumentNullException.ThrowIfNull(target);
		value ??= string.Empty;

		if(!_Entries.TryGetValue(target, out _Entry? e))
		{
			if(value.Length == 0) { return; }
			if(!_Supports(target, kind)) { throw new ArgumentException("The object of type " + target.GetType().Name + " cannot be localized this way.", nameof(target)); }

			_Entries.Add(target, e = new _Entry());
		}
		else if((value.Length > 0) && !_Supports(target, kind))
		{
			throw new ArgumentException("The object of type " + target.GetType().Name + " cannot be localized this way.", nameof(target));
		}

		_Slot slot = e[kind];
		if(value.Length == 0)
		{
			if(slot.Captured) { _SetValue(target, kind, slot.DefaultText); }
			slot.Clear();

			if(e.IsEmpty) { _Entries.Remove(target); }
			return;
		}

		slot.Symbol = value;
		if(slot.Captured || _HasLocalized) { _Localize(target, kind, slot); }
	}


	/// <summary>Applies the reading direction of the current locale to the window or panel.</summary>
	private void _ApplyDirection()
	{
		if(_Root is null) { return; }

		if(Locale.Current?.RightToLeft ?? false)
		{
			if(TextDirection.Get(_Root) != TextFlow.RIGHT_TO_LEFT) { TextDirection.Set(_Root, TextFlow.RIGHT_TO_LEFT); }
			_DirectionApplied = true;
		}
		else if(_DirectionApplied)
		{
			TextDirection.Set(_Root, TextFlow.INHERIT);
			_DirectionApplied = false;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Raises the <see cref="Localized"/> event.</summary>
	/// <param name="e">Event arguments.</param>
	protected virtual void _OnLocalized(EventArgs e)
	{
		Localized?.Invoke(this, e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public events                                                                                                    //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Occurs after the provider has localized the objects.</summary>
	/// <remarks>Use this event to update texts that are composed in code.</remarks>
	public event EventHandler? Localized;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Registers the text of a type that has no string property <c>Text</c>, or whose localized text is another
	///          property.</summary>
	/// <typeparam name="T">Type.</typeparam>
	/// <param name="get">Function that returns the text of an object.</param>
	/// <param name="set">Action that sets the text of an object.</param>
	/// <remarks>The registration applies to all providers and to derived types; the registration of the nearest base type wins.
	///          Windows, menu items, tool items, grid columns and commands are registered by default.</remarks>
	/// <exception cref="ArgumentNullException">Thrown when a function is NULL.</exception>
	public static void RegisterText<T>(Func<T, string?> get, Action<T, string?> set) where T: class
	{
		ArgumentNullException.ThrowIfNull(get);
		ArgumentNullException.ThrowIfNull(set);

		lock(_Texts) { _Texts[typeof(T)] = (m => get((T) m), (m, v) => set((T) m, v)); }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the window or panel whose texts are localized, NULL if the provider is not bound.</summary>
	public Control? Root
	{
		get { return _Root; }
	}


	/// <summary>Gets or sets if the objects are localized automatically when the current locale changes.</summary>
	public bool AutoUpdate
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if localizable items in the controls of the window or panel are localized.</summary>
	/// <remarks>Items of themed combo boxes, themed tree views, list controls (list boxes, drop-downs, combo boxes) and grid views
	///          that implement <see cref="ILocalizable"/> are localized, and so are controls that implement
	///          <see cref="ILocalizable"/>.</remarks>
	public bool LocalizeItems
	{
		get; set;
	} = true;


	/// <summary>Gets or sets if the reading direction of the current locale is applied to the window or panel.</summary>
	/// <remarks>If set, the window or panel is laid out from right to left (<see cref="TextDirection"/>) while the current locale
	///          reads from right to left (<see cref="Locale.RightToLeft"/>); when the locale changes to a left-to-right locale, it
	///          inherits the direction again. A direction set by the application is not changed for left-to-right locales. Unlike the Windows
	///          Forms component, the provider applies the direction by default. Clearing the property gives the window or panel
	///          the inherited direction again.</remarks>
	public bool ApplyRightToLeft
	{
		get { return _ApplyRightToLeft; }
		set
		{
			if(value == _ApplyRightToLeft) { return; }

			_ApplyRightToLeft = value;
			if(value)
			{
				if(_HasLocalized) { _ApplyDirection(); }
			}
			else if(_DirectionApplied && (_Root is not null))
			{
				TextDirection.Set(_Root, TextFlow.INHERIT);
				_DirectionApplied = false;
			}
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the locale symbol for the text of an object.</summary>
	/// <param name="target">Object.</param>
	/// <returns>Returns the locale symbol, an empty string if no symbol is set.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the object is NULL.</exception>
	public virtual string GetLocaleSymbol(object target)
	{
		return _GetSymbol(target, _Kind.TEXT);
	}


	/// <summary>Sets the locale symbol for the text of an object.</summary>
	/// <param name="target">Object: a control, window, menu item, tool item, grid column, command or an object of a registered
	///                      type.</param>
	/// <param name="value">Locale symbol, NULL or empty to remove the symbol.</param>
	/// <exception cref="ArgumentNullException">Thrown when the object is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the object has no text.</exception>
	public virtual void SetLocaleSymbol(object target, string? value)
	{
		_SetSymbol(target, _Kind.TEXT, value);
	}


	/// <summary>Gets the locale symbol for the tool tip of an object.</summary>
	/// <param name="target">Object.</param>
	/// <returns>Returns the locale symbol, an empty string if no symbol is set.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the object is NULL.</exception>
	public virtual string GetToolTipLocaleSymbol(object target)
	{
		return _GetSymbol(target, _Kind.TOOL_TIP);
	}


	/// <summary>Sets the locale symbol for the tool tip of an object.</summary>
	/// <param name="target">Object with a string property <c>ToolTip</c>: a control, menu item, tool item, command or dock
	///                      button.</param>
	/// <param name="value">Locale symbol, NULL or empty to remove the symbol.</param>
	/// <exception cref="ArgumentNullException">Thrown when the object is NULL.</exception>
	/// <exception cref="ArgumentException">Thrown when the object has no tool tip.</exception>
	/// <remarks>This replaces the <c>LocalizableToolTip</c> component of Windows Forms, because Eto.Forms keeps tool tips in the
	///          controls.</remarks>
	public virtual void SetToolTipLocaleSymbol(object target, string? value)
	{
		_SetSymbol(target, _Kind.TOOL_TIP, value);
	}


	/// <summary>Gets the locale symbol for the accessible name of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the locale symbol, an empty string if no symbol is set.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public virtual string GetAccessibleNameLocaleSymbol(Control control)
	{
		return _GetSymbol(control, _Kind.ACCESSIBLE_NAME);
	}


	/// <summary>Sets the locale symbol for the accessible name of a control (<see cref="Accessibility.SetName(Control, string?)"/>).</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Locale symbol, NULL or empty to remove the symbol.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public virtual void SetAccessibleNameLocaleSymbol(Control control, string? value)
	{
		_SetSymbol(control, _Kind.ACCESSIBLE_NAME, value);
	}


	/// <summary>Gets the locale symbol for the accessible description of a control.</summary>
	/// <param name="control">Control.</param>
	/// <returns>Returns the locale symbol, an empty string if no symbol is set.</returns>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public virtual string GetAccessibleDescriptionLocaleSymbol(Control control)
	{
		return _GetSymbol(control, _Kind.ACCESSIBLE_DESCRIPTION);
	}


	/// <summary>Sets the locale symbol for the accessible description of a control
	///          (<see cref="Accessibility.SetDescription(Control, string?)"/>).</summary>
	/// <param name="control">Control.</param>
	/// <param name="value">Locale symbol, NULL or empty to remove the symbol.</param>
	/// <exception cref="ArgumentNullException">Thrown when the control is NULL.</exception>
	public virtual void SetAccessibleDescriptionLocaleSymbol(Control control, string? value)
	{
		_SetSymbol(control, _Kind.ACCESSIBLE_DESCRIPTION, value);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the LocaleChanged event of <see cref="Locale"/>.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The event may be raised on any thread; localization is marshaled to the user interface thread.</remarks>
	private static void _Locale_LocaleChanged(object? sender, EventArgs e)
	{
		if(Application.Instance is not Application application) { return; }

		if(application.IsUIThread)
		{
			_UpdateAll();
		}
		else { application.AsyncInvoke(_UpdateAll); }
	}


	/// <summary>Handles the PreLoad event of the window or panel.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Root_PreLoad(object? sender, EventArgs e)
	{
		Localize();
	}


	/// <summary>Handles the Closed event of the window.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Window_Closed(object? sender, EventArgs e)
	{
		Dispose();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IDisposable                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Releases the objects and ends the automatic localization.</summary>
	public void Dispose()
	{
		if(_Disposed) { return; }

		_Disposed = true;
		if(_Root is not null)
		{
			_Root.PreLoad -= _Root_PreLoad;
			if(_Root is Window window) { window.Closed -= _Window_Closed; }
		}
		_Entries.Clear();

		lock(_Providers) { _Providers.RemoveAll(m => !m.TryGetTarget(out LocaleProvider? p) || (p == this)); }
		GC.SuppressFinalize(this);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] ILocalizable                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Localizes the objects with the texts of the current locale.</summary>
	/// <remarks>Raises <see cref="Localized"/>. Calls while the provider is localizing are ignored.</remarks>
	public virtual void Localize()
	{
		if(_Disposed || _Localizing) { return; }

		_Localizing = true;
		_HasLocalized = true;
		try
		{
			foreach(KeyValuePair<object, _Entry> i in _Entries.ToArray())
			{
				if((i.Key is Widget widget) && widget.IsDisposed)
				{
					_Entries.Remove(i.Key);
					continue;
				}

				foreach(_Kind j in Enum.GetValues<_Kind>()) { _Localize(i.Key, j, i.Value[j]); }
			}

			if(_Root is not null)
			{
				if(LocalizeItems)
				{
					_LocalizeItems(_Root);
					if(_Root is Container container) { foreach(Control i in container.Children) { _LocalizeItems(i); } }
				}
				if(_ApplyRightToLeft) { _ApplyDirection(); }
			}
		}
		finally { _Localizing = false; }

		_OnLocalized(EventArgs.Empty);
	}
}
