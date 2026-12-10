namespace Robbiblubber.Localization.Editor;

using System.Globalization;
using System.Runtime.Versioning;

using Robbiblubber.Localization.Definition;
using Robbiblubber.Localization.Generation;
using Robbiblubber.Spellbook.Controls;
using Robbiblubber.Spellbook.Controls.Themes;
using Robbiblubber.Util.LanguageModels;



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

	/// <summary>Completed files in the help translation.</summary>
	private readonly ProgressMeter? _ProgressFiles;

	/// <summary>Current help file and its position in the folder.</summary>
	private readonly ToolStripStatusLabel? _LabelFile;

	/// <summary>Starts translation.</summary>
	private readonly ThemedButton _Generate = new() { AutoSize = true, Enabled = false };

	/// <summary>Closes the dialog or cancels an active translation.</summary>
	private readonly ThemedButton _Cancel = new() { AutoSize = true };

	/// <summary>Generator configured for the selected provider.</summary>
	private readonly LocaleGenerator? _Generator;

	/// <summary>Snapshot of the source table.</summary>
	private readonly LanguageTable? _Source;

	/// <summary>Selected help translation model.</summary>
	private readonly ModelConfiguration? _HelpModel;

	/// <summary>Source help directory.</summary>
	private readonly ThemedTextBox _TextSource = new() { Dock = DockStyle.Fill };

	/// <summary>Translated help directory.</summary>
	private readonly ThemedTextBox _TextTarget = new() { Dock = DockStyle.Fill };

	/// <summary>Folder fields and browse buttons.</summary>
	private readonly TableLayoutPanel _PanelFolders = new() { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, RowCount = 4 };

	/// <summary>Cancellation source while translation is in progress.</summary>
	private CancellationTokenSource? _Operation;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a window for the configured provider and source table.</summary>
	/// <param name="generator">Configured language generator.</param>
	/// <param name="source">Current table snapshot.</param>
	internal _GenerateWindow(LocaleGenerator generator, LanguageTable source): this((ModelConfiguration?) null)
	{
		_Generator = generator;
		_Source = source;
	}

	/// <summary>Creates a window for translating the selected help folder.</summary>
	/// <param name="model">Selected language model.</param>
	internal _GenerateWindow(ModelConfiguration? model)
	{
		_HelpModel = model;
		bool help = model != null;
		Text = help ? "led:helptranslate.title".LookUp("Translate Help") : "led:generate.title".LookUp("Generate Language Table");
		FormBorderStyle = FormBorderStyle.FixedDialog;
		StartPosition = FormStartPosition.CenterParent;
		MinimizeBox = MaximizeBox = ShowInTaskbar = false;
		AutoScaleDimensions = new SizeF(96, 96);
		AutoScaleMode = AutoScaleMode.Dpi;
		ClientSize = help ? new Size(560, 267) : new Size(420, 120);

		TableLayoutPanel layout = new() { Dock = DockStyle.Fill, Padding = new Padding(12), ColumnCount = 1, RowCount = help ? 5 : 4 };
		layout.ColumnStyles.Add(new(SizeType.Percent, 100));
		if(help)
		{
			layout.RowStyles.Add(new(SizeType.AutoSize));
			_PanelFolders.ColumnStyles.Add(new(SizeType.Percent, 100));
			_PanelFolders.ColumnStyles.Add(new(SizeType.AutoSize));
			_AddFolderField(0, _TextSource, "led:helptranslate.source".LookUp("Choose the source help folder"));
			_AddFolderField(2, _TextTarget, "led:helptranslate.target".LookUp("Choose the destination folder"));
			layout.Controls.Add(_PanelFolders, 0, 0);
		}
		int first = help ? 1 : 0;
		layout.RowStyles.Add(new(SizeType.AutoSize));
		layout.RowStyles.Add(new(SizeType.AutoSize));
		layout.RowStyles.Add(new(SizeType.Percent, 100));
		layout.RowStyles.Add(new(SizeType.AutoSize));
		Controls.Add(layout);

		Label label = new() { AutoSize = true, Text = "led:generate.language".LookUp("Target language") };
		layout.Controls.Add(label, 0, first);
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
		layout.Controls.Add(_Language, 0, first + 1);
		if(help)
		{
			StatusStrip status = new() { Dock = DockStyle.Bottom, SizingGrip = false, ShowItemToolTips = true };
			_ProgressFiles = new() { Size = new Size(104, 14), TabStop = false };
			ToolStripControlHost meter = new(_ProgressFiles) { AutoSize = false, Size = _ProgressFiles.Size };
			_LabelFile = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft, AutoToolTip = false };
			status.Items.AddRange(new ToolStripItem[] { meter, _LabelFile });
			Controls.Add(status);
		}
		else { layout.Controls.Add(_Status, 0, first + 2); }

		FlowLayoutPanel buttons = new() { Dock = DockStyle.Fill, AutoSize = true, FlowDirection = FlowDirection.RightToLeft };
		_Generate.Text = help ? "led:helptranslate.start".LookUp("Translate") : "led:generate.start".LookUp("Generate");
		_Cancel.Text = "led:generate.cancel".LookUp("Cancel");
		buttons.Controls.AddRange([_Cancel, _Generate]);
		layout.Controls.Add(buttons, 0, first + 3);
		AcceptButton = _Generate;
		CancelButton = _Cancel;
		_Cancel.DialogResult = DialogResult.None;
		ActiveControl = help ? _TextSource : _Language;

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

	/// <summary>Adds an editable path and its directory picker.</summary>
	/// <param name="row">Label row.</param>
	/// <param name="field">Path field.</param>
	/// <param name="caption">Localized label and picker caption.</param>
	private void _AddFolderField(int row, ThemedTextBox field, string caption)
	{
		Label label = new() { Text = caption, AutoSize = true };
		field.AccessibleName = caption;
		ThemedButton browse = new() { Text = "…", AccessibleName = caption, AutoSize = true };
		_PanelFolders.RowStyles.Add(new(SizeType.AutoSize));
		_PanelFolders.RowStyles.Add(new(SizeType.AutoSize));
		_PanelFolders.Controls.Add(label, 0, row);
		_PanelFolders.SetColumnSpan(label, 2);
		_PanelFolders.Controls.Add(field, 0, row + 1);
		_PanelFolders.Controls.Add(browse, 1, row + 1);
		field.TextChanged += (_, _) => _UpdateSelection();
		browse.Click += (_, _) =>
		{
			using FolderBrowserDialog dialog = new() { UseDescriptionForTitle = true, Description = caption };
			if(Directory.Exists(field.Text)) { dialog.SelectedPath = field.Text; }
			else if(field == _TextTarget && Directory.Exists(_TextSource.Text))
			{ dialog.SelectedPath = Path.GetDirectoryName(_TextSource.Text) ?? _TextSource.Text; }
			if(dialog.ShowDialog(this) == DialogResult.OK) { field.Text = dialog.SelectedPath; }
		};
	}


	/// <summary>Locks or unlocks the folder inputs while retaining the theme colors of their labels.</summary>
	/// <param name="enabled">Whether the folder inputs are available.</param>
	private void _SetFolderInputsEnabled(bool enabled)
	{
		foreach(Control i in _PanelFolders.Controls)
		{
			if(i is ThemedTextBox or ThemedButton) { i.Enabled = enabled; }
		}
	}


	/// <summary>Enables Generate when a language key has been selected or entered.</summary>
	private void _UpdateSelection()
	{
		_Generate.Enabled = _Operation == null && LocaleGenerator.NormalizeLanguageCode(_Language.Text) != null &&
							(_HelpModel == null || (Directory.Exists(_TextSource.Text.Trim()) && Path.IsPathFullyQualified(_TextSource.Text.Trim()) &&
							 !string.IsNullOrWhiteSpace(_TextTarget.Text) && Path.IsPathFullyQualified(_TextTarget.Text.Trim())));
	}


	/// <summary>Closes the window or requests cancellation of its active operation.</summary>
	private void _CancelGeneration()
	{
		if(_Operation == null) { DialogResult = DialogResult.Cancel; return; }
		_Operation.Cancel();
		_Cancel.Enabled = false;
		string message = "led:generate.cancelling".LookUp("Cancelling…");
		if(_LabelFile != null) { _LabelFile.Text = message; }
		else { _Status.Text = message; }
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
		if(_Source != null && LocaleGenerator.CanCreatePatch(_Source.LocaleKey, code))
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
		_SetFolderInputsEnabled(false);
		_Language.Enabled = _Generate.Enabled = false;
		_Status.Text = _HelpModel != null ? string.Empty : "led:generate.working".LookUp("Generating the language table…");
		bool completed = false;
		DialogResult exit = DialogResult.None;
		try
		{
			if(_HelpModel is { } model)
			{
				string source = _TextSource.Text.Trim();
				string target = _TextTarget.Text.Trim();
				Progress<(int Current, int Completed, int Total, string File)> progress = new(m =>
				{
					if(_Operation != operation || operation.IsCancellationRequested) { return; }
					_ProgressFiles!.Maximum = m.Total;
					_ProgressFiles.Value = m.Completed;
					_LabelFile!.Text = $"{m.Current}/{m.Total}: {m.File}";
					_LabelFile.ToolTipText = m.File;
				});
				if(Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any() &&
				   ThemedMessageBox.Show(this, "led:helptranslate.overwrite".LookUp("Replace matching files in the destination folder?"),
										 Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return; }
				_ProgressFiles!.Value = 0;
				_LabelFile!.Text = _LabelFile.ToolTipText = string.Empty;
				_Cancel.Text = "led:generate.cancel".LookUp("Cancel");
				await Task.Run(() => _HelpTranslator._TranslateAsync(model, source, target, code, progress, operation.Token), operation.Token);
				completed = true;
			}
			else
			{
				var result = await _Generator!.CreateWithReport(_Source!, code, patch, operation.Token);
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
		}
		catch(OperationCanceledException) when(operation.IsCancellationRequested) { exit = DialogResult.Cancel; }
		catch(Exception ex)
		{
			UseWaitCursor = false;
			ThemedMessageBox.Show(this, _HelpModel != null
				? "led:helptranslate.failed".LookUp("Help translation failed.\n\n$ERROR", ("ERROR", ex.Message))
				: "led:generate.failed".LookUp("The table could not be generated.\n\n$ERROR", ("ERROR", ex.Message)),
								  Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
		}
		finally
		{
			_Operation = null;
			UseWaitCursor = false;
			_SetFolderInputsEnabled(true);
			_Language.Enabled = _Cancel.Enabled = true;
			_Status.Text = string.Empty;
			if(_HelpModel != null)
			{
				_ProgressFiles!.Value = completed ? _ProgressFiles.Maximum : 0;
				_LabelFile!.ToolTipText = string.Empty;
				_LabelFile.Text = completed ? "led:helptranslate.done".LookUp("Done.") : string.Empty;
				_Cancel.Text = "led:dialog.close".LookUp("Close");
				if(completed) { _Cancel.Select(); }
			}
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
