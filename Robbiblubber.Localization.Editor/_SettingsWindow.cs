namespace Robbiblubber.Localization.Editor;

using System.Runtime.Versioning;

using Robbiblubber.Spellbook.Controls;
using Robbiblubber.Spellbook.Controls.Themes;
using Robbiblubber.Util.LanguageModels;
using Robbiblubber.Util.LanguageModels.Controls;



/// <summary>This class implements the settings window.</summary>
/// <remarks>A language or theme selected in the window is applied at once, so that the user sees the editor in it. The settings are
///          saved when the window is closed with OK; otherwise the previous language and theme are restored. Changes made in the theme
///          editor are saved when the editor is closed with OK.</remarks>
[SupportedOSPlatform("windows")]
internal sealed partial class _SettingsWindow: Form
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	/// <summary>Language when the window was opened.</summary>
	private readonly Locale? _OriginalLocale;

	/// <summary>Theme when the window was opened.</summary>
	private readonly Theme _OriginalTheme;

	/// <summary>Pending changes per scope, isolated until Settings is accepted.</summary>
	private readonly Dictionary<bool, _AiSettingsDraft> _AiDrafts = new();


	/// <summary>Indicates that the password checkbox is being initialized for a scope.</summary>
	private bool _LoadingAiScope;


	/// <summary>Indicates that the selected scope can be edited.</summary>
	private bool _AiScopeAvailable;


	/// <summary>Cancellation source while committing Settings.</summary>
	private CancellationTokenSource? _Saving;


	/// <summary>Indicates that the atomic file write has started and must finish.</summary>
	private bool _Writing;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	/// <summary>Creates a new instance of this class.</summary>
	public _SettingsWindow(): this(false) {}


	/// <summary>Creates the settings window for an optional AI setup action.</summary>
	/// <param name="openAiTab">Whether to select the AI tab when opening.</param>
	internal _SettingsWindow(bool openAiTab)
	{
		InitializeComponent();
		if(openAiTab) { _TabMain.SelectedTab = _PageAi; }
		_CheckEnableAi.Checked = _Settings._EnableAiSupport;
		_CheckEnableAi.CheckedChanged += _CheckEnableAi_CheckedChanged;
		_UpdateAiControls();

		_OriginalLocale = Locale.Current;
		_SelectorLanguage.SelectedLocale = Locale.Current;
		_OriginalTheme = ThemeManager.Theme;
		Locale.LocaleChanged += _Locale_LocaleChanged;
		Shown += _SettingsWindow_Shown;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// protected methods                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	/// <summary>Restores the previous language and theme if the window has not been closed with OK.</summary>
	/// <param name="e">Event arguments.</param>
	protected override void OnFormClosed(FormClosedEventArgs e)
	{
		if((DialogResult != DialogResult.OK) && (_OriginalLocale is not null) && (Locale.Current?.Key != _OriginalLocale.Key))
		{
			Locale.Current = _OriginalLocale;
		}
		if((DialogResult != DialogResult.OK) && (ThemeManager.Theme != _OriginalTheme) && ThemeManager.Themes.Contains(_OriginalTheme))
		{
			ThemeManager.Theme = _OriginalTheme;
			_Settings._SaveTheme();
		}
		_AiDrafts.Clear();
		Locale.LocaleChanged -= _Locale_LocaleChanged;
		base.OnFormClosed(e);
	}


	/// <inheritdoc/>
	protected override void OnFormClosing(FormClosingEventArgs e)
	{
		if(_Saving != null && e.CloseReason == CloseReason.UserClosing)
		{
			e.Cancel = true;
			if(!_Writing) { _Saving.Cancel(); }
		}
		base.OnFormClosing(e);
	}


	/// <summary>Help requested (F1): shows the help page about the settings.</summary>
	/// <param name="hevent">Event arguments.</param>
	protected override void OnHelpRequested(HelpEventArgs hevent)
	{
		_Help._Show(this, "settings");
		hevent.Handled = true;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or opens a draft for the selected scope.</summary>
	/// <param name="shared">True for shared settings, false for local settings.</param>
	/// <returns>Returns the settings draft.</returns>
	private _AiSettingsDraft _GetAiDraft(bool shared)
	{
		if(!_AiDrafts.TryGetValue(shared, out _AiSettingsDraft? draft))
		{
			draft = new(new ModelConfigurationFile(_Settings._ModelFileName, shared));
			_AiDrafts.Add(shared, draft);
		}
		return draft;
	}


	/// <summary>Enables AI options only while AI is enabled and settings are editable.</summary>
	private void _UpdateAiControls()
	{
		_CheckEnableAi.Enabled = _Saving == null;
		_CheckGlobalAi.Enabled = _CheckEnableAi.Enabled && _CheckEnableAi.Checked;
		_CheckProtectAi.Enabled = _LinkConfigureAi.Enabled = _CheckGlobalAi.Enabled && _AiScopeAvailable;
	}


	/// <summary>Shows the protection state of the selected file without unlocking it.</summary>
	private void _ShowAiScope()
	{
		_LoadingAiScope = true;
		try
		{
			_AiScopeAvailable = _CheckEnableAi.Checked;
			_LabelAiStatus.Text = string.Empty;
			if(_CheckEnableAi.Checked) { _CheckProtectAi.Checked = _GetAiDraft(_CheckGlobalAi.Checked)._Protect; }
		}
		catch(Exception ex)
		{
			_CheckProtectAi.Checked = false;
			_AiScopeAvailable = false;
			_LabelAiStatus.Text = ex.Message;
		}
		finally { _LoadingAiScope = false; _UpdateAiControls(); }
	}


	/// <summary>Loads the draft, requesting and retaining its password only for this settings session.</summary>
	/// <param name="draft">Draft for the selected configuration file.</param>
	/// <returns>Returns the configuration, or null if unlocking was cancelled.</returns>
	private ModelConfiguration? _ReadAiDraft(_AiSettingsDraft draft)
	{
		if(draft._Configuration != null) { return draft._Configuration; }
		if(!draft._File.IsPasswordProtected)
		{
			ModelConfiguration model = draft._File.Read();
			draft._Configuration = model;
			return model;
		}

		ModelConfiguration? unlocked = null;
		string? password = ModelSettingsWindow.RequestPassword(this, Path.GetFileName(draft._File.Path), LocalizationExtensions.LookUp, async input =>
		{
			unlocked = await Task.Run(() => draft._File.Read(input));
			return true;
		});
		if(password == null) { return null; }

		draft._Password = password;
		draft._Configuration = unlocked;
		return unlocked;
	}


	/// <summary>Writes pending changes in the selected scope and returns whether Settings can close.</summary>
	/// <param name="draft">Draft for the selected configuration file.</param>
	/// <returns>Returns false if a password prompt or model preparation was cancelled.</returns>
	private async Task<bool> _CommitAiAsync(_AiSettingsDraft draft)
	{
		ModelConfiguration? model = _ReadAiDraft(draft);
		if(model == null) { return false; }
		if(draft._Protect && draft._Password == null)
		{
			draft._Password = ModelSettingsWindow.RequestPassword(this, Path.GetFileName(draft._File.Path), LocalizationExtensions.LookUp);
			if(draft._Password == null) { return false; }
		}

		using CancellationTokenSource operation = new();
		_Saving = operation;
		_TabMain.SelectedTab = _PageAi;
		_UpdateAiControls();
		_ButtonOK.Enabled = false;
		try
		{
			if(draft._Edited)
			{
				_LabelAiStatus.Text = "llm:working".LookUp("Connecting…");
				await model.PrepareAsync(status =>
				{
					if(_Saving == operation && !_Writing && !operation.IsCancellationRequested) { _LabelAiStatus.Text = status; }
				}, LocalizationExtensions.LookUp, operation.Token);
			}
			operation.Token.ThrowIfCancellationRequested();

			_Writing = true;
			_ButtonCancel.Enabled = false;
			_LabelAiStatus.Text = "llm:saving".LookUp("Saving configuration…");
			await Task.Run(() => draft._File.Save(model, draft._Protect ? draft._Password : null));
			return true;
		}
		catch(OperationCanceledException) when(operation.IsCancellationRequested)
		{
			_LabelAiStatus.Text = "llm:stopped".LookUp("Operation cancelled.");
			return false;
		}
		finally
		{
			_Writing = false;
			_Saving = null;
			_UpdateAiControls();
			_ButtonOK.Enabled = _ButtonCancel.Enabled = true;
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	/// <summary>Language changed: the theme selector shows the names of the built-in themes in the new language.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _Locale_LocaleChanged(object? sender, EventArgs e)
	{
		_SelectorTheme.RefreshTexts();
	}


	/// <summary>Initializes the scope and protection controls after the window opens.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _SettingsWindow_Shown(object? sender, EventArgs e)
	{
		_LoadingAiScope = true;
		_CheckGlobalAi.Checked = _Settings._GetAiSettingsScope();
		_LoadingAiScope = false;
		_ShowAiScope();
	}


	/// <summary>Refreshes model controls when the application-wide switch changes.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _CheckEnableAi_CheckedChanged(object? sender, EventArgs e)
	{
		_ShowAiScope();
	}


	/// <summary>Displays the draft for the newly selected file.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _CheckGlobalAi_CheckedChanged(object? sender, EventArgs e)
	{
		if(!_LoadingAiScope) { _ShowAiScope(); }
	}


	/// <summary>Records the intended protection state in the current draft.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _CheckProtectAi_CheckedChanged(object? sender, EventArgs e)
	{
		if(!_LoadingAiScope) { _GetAiDraft(_CheckGlobalAi.Checked)._Protect = _CheckProtectAi.Checked; }
	}


	/// <summary>Opens the model editor for the selected scope without writing its file.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _LinkConfigureAi_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e)
	{
		try
		{
			_AiSettingsDraft draft = _GetAiDraft(_CheckGlobalAi.Checked);
			ModelConfiguration? model = _ReadAiDraft(draft);
			if(model == null) { return; }
			using ModelSettingsWindow window = new(model, LocalizationExtensions.LookUp);
			ThemeManager.Apply(window);
			if(window.ShowDialog(this) == DialogResult.OK && window.Configuration is ModelConfiguration edited)
			{
				draft._Edited |= (model.Provider, model.OllamaAddress, model.OllamaModel, model.ApiAddress, model.ApiModel, model.ApiKey, model.CopilotModel) !=
								 (edited.Provider, edited.OllamaAddress, edited.OllamaModel, edited.ApiAddress, edited.ApiModel, edited.ApiKey, edited.CopilotModel);
				draft._Configuration = edited;
			}
		}
		catch(Exception ex) { ThemedMessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
	}


	/// <summary>Saves the selected model draft and the editor settings before closing with OK.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private async void _ButtonOK_Click(object? sender, EventArgs e)
	{
		if(_Saving != null) { return; }
		try
		{
			bool shared = _CheckGlobalAi.Checked;
			_AiDrafts.TryGetValue(shared, out _AiSettingsDraft? draft);
			if(_CheckEnableAi.Checked && draft?._NeedsWrite == true && !await _CommitAiAsync(draft)) { return; }

			if((_SelectorLanguage.SelectedLocale is Locale l) && (l.Key != Locale.Current?.Key)) { Locale.Current = l; }
			_Settings._EnableAiSupport = _CheckEnableAi.Checked;
			if(_CheckEnableAi.Checked) { _Settings._UseGlobalAiSettings = shared; }
			_Settings._Save();
			DialogResult = DialogResult.OK;
		}
		catch(Exception ex) { ThemedMessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
	}
}
