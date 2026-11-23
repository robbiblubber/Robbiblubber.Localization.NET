namespace Robbiblubber.Localization.Editor;

using System.Globalization;
using System.Runtime.Versioning;

using Robbiblubber.Localization.Definition;
using Robbiblubber.Localization.Generation;
using Robbiblubber.Spellbook.Controls;
using Robbiblubber.Spellbook.Controls.Themes;



/// <summary>Selects a target language and generates a new language table.</summary>
[SupportedOSPlatform("windows")]
internal sealed class _GenerateWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Target language key with a searchable list of language names.</summary>
	private readonly ThemedComboBox _Language = new()
	{
		Anchor = AnchorStyles.Left | AnchorStyles.Right,
		DropDownStyle = ThemedComboBoxStyle.COMBO,
		AllowFreeText = true,
		MatchMode = ListMatchMode.CONTAINS,
		ShowDetailInDisplay = true
	};

	/// <summary>Current state of the request.</summary>
	private readonly Label _Status = new() { AutoSize = true, Dock = DockStyle.Fill };

	/// <summary>Starts translation.</summary>
	private readonly ThemedButton _Generate = new() { AutoSize = true, Enabled = false };

	/// <summary>Closes the dialog or cancels an active translation.</summary>
	private readonly ThemedButton _Cancel = new() { AutoSize = true };

	/// <summary>Generator configured for the selected provider.</summary>
	private readonly LocaleGenerator _Generator;

	/// <summary>Snapshot of the source table.</summary>
	private readonly LanguageTable _Source;

	/// <summary>Cancellation source while translation is in progress.</summary>
	private CancellationTokenSource? _Operation;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a window for the configured provider and source table.</summary>
	/// <param name="generator">Configured language generator.</param>
	/// <param name="source">Current table snapshot.</param>
	internal _GenerateWindow(LocaleGenerator generator, LanguageTable source)
	{
		_Generator = generator;
		_Source = source;

		Text = "led:generate.title".LookUp("Generate Language Table");
		FormBorderStyle = FormBorderStyle.FixedDialog;
		StartPosition = FormStartPosition.CenterParent;
		MinimizeBox = MaximizeBox = ShowInTaskbar = false;
		AutoScaleDimensions = new SizeF(96, 96);
		AutoScaleMode = AutoScaleMode.Dpi;
		ClientSize = new Size(420, 120);

		TableLayoutPanel layout = new() { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = 4 };
		layout.ColumnStyles.Add(new(SizeType.Percent, 100));
		layout.RowStyles.Add(new(SizeType.AutoSize));
		layout.RowStyles.Add(new(SizeType.AutoSize));
		layout.RowStyles.Add(new(SizeType.Percent, 100));
		layout.RowStyles.Add(new(SizeType.AutoSize));
		Controls.Add(layout);

		Label label = new() { AutoSize = true, Text = "led:generate.language".LookUp("Target language") };
		layout.Controls.Add(label, 0, 0);
		_Language.AccessibleName = label.Text;
		_Language.AccessibleDescription = "led:generate.search".LookUp("Search by language or enter a code (e.g. de-AT)");
		_Language.Items.AddRange(CultureInfo.GetCultures(CultureTypes.NeutralCultures)
			.Where(culture => culture.Name.Length == 2 && culture.Name.Equals(culture.TwoLetterISOLanguageName, StringComparison.OrdinalIgnoreCase))
			.OrderBy(culture => culture.Name, StringComparer.OrdinalIgnoreCase)
			.Select(culture =>
			{
				string name = $"led.languages:{culture.Name}".LookUp(culture.NativeName);
				return new ListItem(culture.Name)
				{
					Detail = name,
					FilterText = $"{culture.Name} {name} {culture.EnglishName} {culture.NativeName}"
				};
			})
			.ToArray());
		layout.Controls.Add(_Language, 0, 1);
		layout.Controls.Add(_Status, 0, 2);

		FlowLayoutPanel buttons = new() { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
		_Generate.Text = "led:generate.start".LookUp("Generate");
		_Cancel.Text = "led:generate.cancel".LookUp("Cancel");
		buttons.Controls.AddRange([_Cancel, _Generate]);
		layout.Controls.Add(buttons, 0, 3);
		AcceptButton = _Generate;
		CancelButton = _Cancel;
		_Cancel.DialogResult = DialogResult.None;
		ActiveControl = _Language;

		_Language.TextChanged += (_, _) => _UpdateSelection();
		_Generate.Click += _Generate_Click;
		_Cancel.Click += (_, _) => _CancelGeneration();
		ThemeManager.Apply(this);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the generated table after OK.</summary>
	internal LanguageTable? _Table { get; private set; }



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Enables Generate when a language key has been selected or entered.</summary>
	private void _UpdateSelection()
	{
		_Generate.Enabled = _Operation == null && LocaleGenerator.NormalizeLanguageCode(_Language.Text) != null;
	}


	/// <summary>Closes the window or requests cancellation of its active operation.</summary>
	private void _CancelGeneration()
	{
		if(_Operation == null) { DialogResult = DialogResult.Cancel; return; }
		_Operation.Cancel();
		_Cancel.Enabled = false;
		_Status.Text = "led:generate.cancelling".LookUp("Cancelling…");
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Runs generation for the entered or selected language.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private async void _Generate_Click(object? sender, EventArgs e)
	{
		if(_Operation != null || LocaleGenerator.NormalizeLanguageCode(_Language.Text) is not string code) { return; }

		bool patch = false;
		if(LocaleGenerator.CanCreatePatch(_Source.LocaleKey, code))
		{
			DialogResult choice = ThemedMessageBox.Show(this,
				"led:generate.patch".LookUp("Generate a $TARGET patch based on $BASE with only the changed texts? Choose No to generate a complete table.",
										  ("TARGET", code), ("BASE", _Source.LocaleKey.Trim())),
				Text, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
			if(choice != DialogResult.Yes && choice != DialogResult.No) { return; }
			patch = choice == DialogResult.Yes;
		}

		using CancellationTokenSource operation = new();
		_Operation = operation;
		UseWaitCursor = true;
		_Language.Enabled = _Generate.Enabled = false;
		_Status.Text = "led:generate.working".LookUp("Generating the language table…");
		DialogResult exit = DialogResult.None;
		try
		{
			var result = await _Generator.CreateWithReport(_Source, code, patch, operation.Token);
			operation.Token.ThrowIfCancellationRequested();
			if(result.Untranslated.Count > 0)
			{
				UseWaitCursor = false;
				_Cancel.Enabled = false;
				const int previewSize = 10;
				string symbols = string.Join(Environment.NewLine, result.Untranslated.Take(previewSize));
				if(result.Untranslated.Count > previewSize) { symbols += Environment.NewLine + "…"; }
				string count = result.Untranslated.Count.ToString(CultureInfo.CurrentCulture);
				string message = patch
					? "led:generate.partialpatch".LookUp("The patch was generated. $COUNT entries will use the base text because their adaptations could not be verified.\n\n$SYMBOLS",
														("COUNT", count), ("SYMBOLS", symbols))
					: "led:generate.partial".LookUp("The table was generated. $COUNT entries still use the source text because their translations could not be verified.\n\n$SYMBOLS",
												   ("COUNT", count), ("SYMBOLS", symbols));
				ThemedMessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
			}
			_Table = result.Table;
			exit = DialogResult.OK;
		}
		catch(OperationCanceledException) when(operation.IsCancellationRequested) { exit = DialogResult.Cancel; }
		catch(Exception ex)
		{
			UseWaitCursor = false;
			ThemedMessageBox.Show(this, "led:generate.failed".LookUp("The table could not be generated.\n\n$ERROR", ("ERROR", ex.Message)),
								  Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
		finally
		{
			_Operation = null;
			UseWaitCursor = false;
			_Language.Enabled = _Cancel.Enabled = true;
			_Status.Text = string.Empty;
			_UpdateSelection();
		}
		if(exit != DialogResult.None) { DialogResult = exit; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] Form                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	protected override void OnHelpRequested(HelpEventArgs hevent)
	{
		_Help._Show(this, "tools");
		hevent.Handled = true;
	}


	/// <inheritdoc/>
	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		if(_Operation != null && e.CloseReason == CloseReason.UserClosing)
		{
			_CancelGeneration();
			e.Cancel = true;
		}
		base.OnFormClosing(e);
	}

}
