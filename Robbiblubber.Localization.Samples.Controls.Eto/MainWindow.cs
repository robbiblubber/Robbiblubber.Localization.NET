namespace Robbiblubber.Localization.Samples.Controls;

using Eto.Drawing;
using Eto.Forms;

using Robbiblubber.Localization.Controls;
using Robbiblubber.Spellbook.Controls;
using Robbiblubber.Spellbook.Controls.Themes;

using Theme = Robbiblubber.Spellbook.Controls.Themes.Theme;



/// <summary>This class implements the main window of the sample application.</summary>
/// <remarks>The left group shows controls localized by a <see cref="LocaleProvider"/> and localizable items. The locale is
///          selected with four <see cref="LocaleSelector"/> controls, one in each style. The options on the right are not
///          localized; all localization events are written to the log. Arabic reads from right to left, so the window is
///          mirrored while it is selected.</remarks>
public sealed class MainWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Maximum number of log entries.</summary>
	private const int _MAX_LOG_ENTRIES = 500;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Locale provider.</summary>
	private readonly LocaleProvider _Provider;

	/// <summary>Locale selectors.</summary>
	private readonly LocaleSelector[] _Selectors;

	/// <summary>Color list.</summary>
	private readonly ListBox _ListColors = new() { Size = new Size(160, 70) };

	/// <summary>Color drop-down.</summary>
	private readonly DropDown _ComboColors = new() { Width = 160 };

	/// <summary>Themed color combo box.</summary>
	private readonly ThemedComboBox _ThemedComboColors = new() { Width = 160 };

	/// <summary>Product grid.</summary>
	private readonly GridView _GridProducts = new() { Size = new Size(220, 80) };

	/// <summary>Food tree.</summary>
	private readonly ThemedTreeView _TreeFood = new() { Size = new Size(220, 110) };

	/// <summary>Name text box.</summary>
	private readonly TextBox _TextName = new() { Width = 220 };

	/// <summary>Newsletter check box.</summary>
	private readonly ThemedCheckBox _CheckNewsletter = new("Subscribe to newsletter");

	/// <summary>Send button.</summary>
	private readonly ThemedButton _ButtonSend = new("Send") { ToolTip = "Sends the form." };

	/// <summary>Status label.</summary>
	private readonly Label _LabelStatus = new();

	/// <summary>Log.</summary>
	private readonly ListBox _ListLog = new() { Size = new Size(460, 260) };



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="themeId">Identifier of the initial theme, NULL for the automatic theme.</param>
	public MainWindow(string? themeId = null)
	{
		if(ThemeManager.Find(themeId ?? string.Empty) is Theme theme) { ThemeManager.Theme = theme; }

		Title = "Localization Controls Sample";
		Padding = new Padding(8);
		_Provider = new LocaleProvider(this);
		_Provider.Localized += _Provider_Localized;
		_Provider.SetLocaleSymbol(this, "sample:title");

		_Selectors = new LocaleSelector[]
		{
			new() { ID = "_SelectorList" },
			new() { ID = "_SelectorButton", DisplayStyle = LocaleSelectorStyle.BUTTON },
			new() { ID = "_SelectorDropDown", DisplayStyle = LocaleSelectorStyle.DROPDOWN_BUTTON },
			new() { ID = "_SelectorArrow", DisplayStyle = LocaleSelectorStyle.ARROW_BUTTON }
		};
		foreach(LocaleSelector i in _Selectors) { i.SelectedLocaleChanged += _Selector_SelectedLocaleChanged; }

		Menu = _CreateMenu();
		ToolBar = _CreateToolBar();
		Content = new TableLayout(new TableRow(_CreateLocaleBar()), new TableRow(new TableLayout(new TableRow(new TableCell(_CreateControlsGroup()), new TableCell(_CreateOptionsGroup(), true))) { Spacing = new Size(8, 8) }) { ScaleHeight = true }) { Spacing = new Size(8, 8) };

		_FillItems();
		_UpdateStatus();
		Locale.LocaleChanged += _Locale_LocaleChanged;
		_LogLocales();

		ThemeManager.Apply(this);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a label whose text is localized.</summary>
	/// <param name="symbol">Locale symbol.</param>
	/// <param name="text">Default text.</param>
	/// <returns>Returns the label.</returns>
	private Label _Label(string symbol, string text)
	{
		Label rval = new() { Text = text, VerticalAlignment = VerticalAlignment.Center };
		_Provider.SetLocaleSymbol(rval, symbol);

		return rval;
	}


	/// <summary>Creates the menu.</summary>
	/// <returns>Returns the menu bar.</returns>
	private MenuBar _CreateMenu()
	{
		ButtonMenuItem exit = new((s, e) => Close()) { Text = "E&xit" };
		ButtonMenuItem file = new() { Text = "&File", Items = { exit } };
		ButtonMenuItem about = new(_MenuHelpAbout_Click) { Text = "&About" };
		ButtonMenuItem help = new() { Text = "&Help", Items = { about } };

		_Provider.SetLocaleSymbol(file, "sample:menu.file");
		_Provider.SetLocaleSymbol(exit, "sample:menu.file.exit");
		_Provider.SetLocaleSymbol(help, "sample:menu.help");
		_Provider.SetLocaleSymbol(about, "sample:menu.help.about");

		return new MenuBar(file, help) { IncludeSystemItems = MenuBarSystemItems.None };
	}


	/// <summary>Creates the tool bar.</summary>
	/// <returns>Returns the tool bar.</returns>
	private ToolBar _CreateToolBar()
	{
		ButtonToolItem save = new() { Text = "Save" };
		ButtonToolItem open = new() { Text = "Open" };
		save.Click += (s, e) => _Log($"Tool bar: \"{save.Text}\" clicked.");
		open.Click += (s, e) => _Log($"Tool bar: \"{open.Text}\" clicked.");

		_Provider.SetLocaleSymbol(save, "sample:tool.save");
		_Provider.SetLocaleSymbol(open, "sample:tool.open");

		return new ToolBar() { Items = { save, open } };
	}


	/// <summary>Creates the row with the locale selectors.</summary>
	/// <returns>Returns the layout.</returns>
	private Control _CreateLocaleBar()
	{
		TableRow row = new(_Label("sample:label.locale", "Language:"));
		foreach(LocaleSelector i in _Selectors) { row.Cells.Add(i); }
		row.Cells.Add(null);

		return new TableLayout(row) { Spacing = new Size(6, 0) };
	}


	/// <summary>Creates the group with the localized controls.</summary>
	/// <returns>Returns the group box.</returns>
	private Control _CreateControlsGroup()
	{
		_Provider.SetAccessibleNameLocaleSymbol(_TextName, "sample:text.name.name");
		_Provider.SetAccessibleDescriptionLocaleSymbol(_TextName, "sample:text.name.description");
		_Provider.SetLocaleSymbol(_CheckNewsletter, "sample:check.newsletter");
		_Provider.SetLocaleSymbol(_ButtonSend, "sample:button.send");
		_Provider.SetToolTipLocaleSymbol(_ButtonSend, "sample:button.send.tip");
		_ButtonSend.Click += _ButtonSend_Click;
		_ListColors.SelectedIndexChanged += (s, e) => _UpdateStatus();

		GridColumn product = new() { HeaderText = "Product", DataCell = new TextBoxCell { Binding = Binding.Property((_Product m) => m.Text) }, Width = 120 };
		GridColumn price = new() { HeaderText = "Price", DataCell = new TextBoxCell { Binding = Binding.Property((_Product m) => m.Price) }, Width = 70 };
		_GridProducts.Columns.Add(product);
		_GridProducts.Columns.Add(price);
		_Provider.SetLocaleSymbol(product, "sample:column.product");
		_Provider.SetLocaleSymbol(price, "sample:column.price");

		TableLayout layout = new()
		{
			Spacing = new Size(6, 6),
			Rows =
			{
				new TableRow(_Label("sample:label.name", "Name:"), _TextName),
				new TableRow(null, _CheckNewsletter),
				new TableRow(null, TableLayout.HorizontalScaled(_ButtonSend, null)),
				new TableRow(null, _Label("sample:label.missing", "This text has no translation (default text).")),
				new TableRow(_Label("sample:label.list", "List box:"), _ListColors),
				new TableRow(_Label("sample:label.combo", "Combo box:"), _ComboColors),
				new TableRow(_Label("sample:label.themedcombo", "Themed combo box:"), _ThemedComboColors),
				new TableRow(_Label("sample:label.listview", "List view:"), _GridProducts),
				new TableRow(_Label("sample:label.tree", "Tree view:"), _TreeFood),
				new TableRow(null, _LabelStatus),
				null
			}
		};

		ThemedGroupBox rval = new("Localized controls", layout);
		_Provider.SetLocaleSymbol(rval, "sample:group.controls");

		return rval;
	}


	/// <summary>Creates the group with the options, which are not localized.</summary>
	/// <returns>Returns the group box.</returns>
	private Control _CreateOptionsGroup()
	{
		DropDown themes = new();
		foreach(Theme i in ThemeManager.Themes) { themes.Items.Add(new ListItem() { Text = i.Name, Key = i.Id, Tag = i }); }
		themes.SelectedKey = ThemeManager.Theme.Id;
		themes.SelectedValueChanged += (s, e) =>
		{
			if(themes.SelectedValue is not ListItem { Tag: Theme theme }) { return; }

			ThemeManager.Theme = theme;
			ThemeManager.Apply(this);
			_Log($"Theme: {theme.Name}");
		};

		CheckBox autoUpdate = new() { Text = "Provider: AutoUpdate", Checked = true };
		CheckBox localizeItems = new() { Text = "Provider: LocalizeItems", Checked = true };
		CheckBox rightToLeft = new() { Text = "ApplyRightToLeft (provider and SpellbookLocalization)", Checked = true };
		CheckBox autoApply = new() { Text = "Selectors: AutoApply", Checked = true };
		CheckBox dark = new() { Text = "Selectors: dark" };
		CheckBox fallback = new() { Text = "Locale.PreferFallback" };

		autoUpdate.CheckedChanged += (s, e) => _Provider.AutoUpdate = (autoUpdate.Checked == true);
		localizeItems.CheckedChanged += (s, e) => _Provider.LocalizeItems = (localizeItems.Checked == true);
		rightToLeft.CheckedChanged += (s, e) => _Provider.ApplyRightToLeft = SpellbookLocalization.ApplyRightToLeft = (rightToLeft.Checked == true);
		autoApply.CheckedChanged += (s, e) => { foreach(LocaleSelector i in _Selectors) { i.AutoApply = (autoApply.Checked == true); } };
		dark.CheckedChanged += (s, e) => { foreach(LocaleSelector i in _Selectors) { i.Colors.Theme = ((dark.Checked == true) ? Theme.DARK : null); } };
		fallback.CheckedChanged += (s, e) =>
		{
			Locale.PreferFallback = (fallback.Checked == true);
			_Provider.Localize();
		};

		Button localize = new((s, e) => _Provider.Localize()) { Text = "Localize now" };
		Button reload = new((s, e) => { Locale.Reload(); _LogLocales(); }) { Text = "Reload locales" };
		Button standard = new((s, e) => Locale.Current = null) { Text = "Select default locale" };
		Button thread = new(_ButtonThread_Click) { Text = "Next locale from background thread" };
		Button issues = new((s, e) => _LogLocales()) { Text = "Log locales and issues" };
		Button eto = new(_ButtonEto_Click) { Text = "Log Eto texts" };
		Button message = new(_MenuHelpAbout_Click) { Text = "Show message box" };
		Button clear = new((s, e) => _ListLog.Items.Clear()) { Text = "Clear log" };

		TableLayout layout = new()
		{
			Spacing = new Size(6, 6),
			Rows =
			{
				TableLayout.Horizontal(4, new Label { Text = "Theme:", VerticalAlignment = VerticalAlignment.Center }, themes, null),
				autoUpdate, localizeItems, rightToLeft, autoApply, dark, fallback,
				TableLayout.HorizontalScaled(4, localize, reload, standard),
				TableLayout.HorizontalScaled(4, thread, issues),
				TableLayout.HorizontalScaled(4, eto, message, clear),
				new Label { Text = "Log" },
				new TableRow(_ListLog) { ScaleHeight = true }
			}
		};

		return new ThemedGroupBox("Options (not localized)", layout);
	}


	/// <summary>Writes a log entry.</summary>
	/// <param name="message">Message.</param>
	private void _Log(string message)
	{
		_ListLog.Items.Add($"{DateTime.Now:HH:mm:ss.fff}  {message}");
		while(_ListLog.Items.Count > _MAX_LOG_ENTRIES) { _ListLog.Items.RemoveAt(0); }
		_ListLog.SelectedIndex = (_ListLog.Items.Count - 1);
	}


	/// <summary>Writes the available locales and the loading issues to the log.</summary>
	private void _LogLocales()
	{
		foreach(Locale i in Locale.Locales)
		{
			_Log($"Locale {i.Key,-6} \"{i.Name}\"  default = {i.IsDefault}, right to left = {i.RightToLeft}, icons = {i.HasSmallIcon}/{i.HasLargeIcon}");
		}
		_Log($"Current = {Locale.Current?.Key ?? "(none)"}, fallback = {Locale.Fallback?.Key ?? "(none)"}, {Locale.Issues.Count} issue(s)");
		foreach(LocalizationIssue i in Locale.Issues) { _Log($"Issue: {i.Resource}: {i.Message}"); }
	}


	/// <summary>Fills the lists with localizable items.</summary>
	private void _FillItems()
	{
		(string Symbol, string Text, Color Color)[] colors = new[]
		{
			("sample:color.red", "Red", Eto.Drawing.Colors.Red), ("sample:color.green", "Green", Eto.Drawing.Colors.Green), ("sample:color.blue", "Blue", Eto.Drawing.Colors.Blue)
		};

		foreach((string Symbol, string Text, Color Color) i in colors)
		{
			Bitmap image = new(16, 16, PixelFormat.Format32bppRgba);
			using(Graphics g = new(image))
			{
				g.FillRectangle(i.Color, 2, 2, 12, 12);
				g.DrawRectangle(Eto.Drawing.Colors.Gray, 2, 2, 11, 11);
			}

			_ListColors.Items.Add(new LocalizableItem(i.Symbol, i.Text, i.Color));
			_ComboColors.Items.Add(new LocalizableItem(i.Symbol, i.Text, i.Color));
			_ThemedComboColors.Items.Add(new LocalizableItem(i.Symbol, i.Text, i.Color) { Image = image, Detail = i.Color.ToHex(false) });
		}
		_ComboColors.SelectedIndex = 0;
		_ThemedComboColors.SelectedIndex = 0;

		_GridProducts.DataStore = new List<_Product> { new("sample:product.apple", "Apple", "1.20"), new("sample:product.pear", "Pear", "0.90") };

		_TreeFood.Nodes.Add(new LocalizableTreeNode("sample:node.fruit", "Fruit", new LocalizableTreeNode("sample:product.apple", "Apple"), new LocalizableTreeNode("sample:product.pear", "Pear")));
		_TreeFood.Nodes.Add(new LocalizableTreeNode("sample:node.vegetables", "Vegetables", new LocalizableTreeNode("sample:node.carrot", "Carrot")));
		_TreeFood.ExpandAll();
	}


	/// <summary>Updates the status text.</summary>
	/// <remarks>The text is composed in code with a placeholder.</remarks>
	private void _UpdateStatus()
	{
		_LabelStatus.Text = "sample:status.count".LookUp("$COUNT colors selected", ("COUNT", ((_ListColors.SelectedIndex < 0) ? 0 : 1)));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the LocaleChanged event of <see cref="Locale"/>.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Locale_LocaleChanged(object? sender, EventArgs e)
	{
		string text = $"Locale.LocaleChanged on thread {Environment.CurrentManagedThreadId}: current = {Locale.Current?.Key ?? "(none)"}";
		Application.Instance.AsyncInvoke(() => _Log(text));
	}


	/// <summary>Handles the Localized event of the provider.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Provider_Localized(object? sender, EventArgs e)
	{
		_UpdateStatus();
		_Log($"LocaleProvider.Localized on thread {Environment.CurrentManagedThreadId}: title = \"{Title}\", direction = {TextDirection.GetEffective(this)}");
	}


	/// <summary>Handles the SelectedLocaleChanged event of the selectors.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _Selector_SelectedLocaleChanged(object? sender, EventArgs e)
	{
		if(sender is LocaleSelector s) { _Log($"{s.ID}.SelectedLocaleChanged: {s.SelectedLocale?.Key ?? "(none)"}"); }
	}


	/// <summary>Handles the Click event of the about menu item.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _MenuHelpAbout_Click(object? sender, EventArgs e)
	{
		DialogResult result = ThemedMessageBox.Show(this, "sample:about.text".LookUp("Robbiblubber Localization Controls sample."), Title, MessageBoxButtons.YesNoCancel);
		_Log($"Message box: {result}");
	}


	/// <summary>Handles the Click event of the send button.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonSend_Click(object? sender, EventArgs e)
	{
		_Log($"Send: name = \"{_TextName.Text}\", newsletter = {_CheckNewsletter.Checked}, accessible name = \"{Accessibility.GetName(_TextName)}\", "
		   + $"accessible description = \"{Accessibility.GetDescription(_TextName)}\", tool tip = \"{_ButtonSend.ToolTip}\"");
	}


	/// <summary>Handles the Click event of the background thread button.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private void _ButtonThread_Click(object? sender, EventArgs e)
	{
		Task.Run(() =>
		{
			LocaleCollection locales = Locale.Locales;
			if(locales.Count == 0) { return; }

			int index = ((Locale.Current is null) ? -1 : locales.IndexOf(Locale.Current));
			Locale.Current = locales[(index + 1) % locales.Count];
		});
	}


	/// <summary>Handles the Click event of the Eto texts button.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>Eto.Forms asks <see cref="Application.LocalizeString"/> for these texts when it creates dialogs and menus.</remarks>
	private void _ButtonEto_Click(object? sender, EventArgs e)
	{
		string[] texts = { "&Yes", "&No", "OK", "Cancel", "&File", "&Help", "About", "Error" };
		_Log("Eto texts: " + string.Join(", ", texts.Select(m => $"{m} = {Application.Instance.Localize(this, m)}")));
		_Log("Eto shortcut: " + (Keys.Control | Keys.Shift | Keys.S).ToShortcutString());
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Window                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnClosed(EventArgs e)
	{
		Locale.LocaleChanged -= _Locale_LocaleChanged;
		base.OnClosed(e);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [class] _Product                                                                                                 //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>This class implements a localizable product of the grid.</summary>
	private sealed class _Product: LocalizableItem
	{
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// constructors                                                                                                 //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Creates a new instance of this class.</summary>
		/// <param name="localeSymbol">Locale symbol.</param>
		/// <param name="defaultText">Default text.</param>
		/// <param name="price">Price.</param>
		public _Product(string localeSymbol, string defaultText, string price): base(localeSymbol, defaultText)
		{
			Price = price;
		}



		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////
		// public properties                                                                                            //
		//////////////////////////////////////////////////////////////////////////////////////////////////////////////////

		/// <summary>Gets the price.</summary>
		public string Price
		{
			get;
		}
	}
}
