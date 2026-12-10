namespace Robbiblubber.Localization.Editor;

using System.Security.Cryptography;

using Robbiblubber.Localization.Generation;
using Robbiblubber.Spellbook.Controls;
using Robbiblubber.Util.LanguageModels;
using Robbiblubber.Util.LanguageModels.Controls;



internal partial class _DocumentWindow
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Reads the effective AI configuration, unlocking the settings file if necessary.</summary>
	/// <param name="model">Configured model, or NULL when settings are disabled or incomplete.</param>
	/// <returns>Returns FALSE when the user cancels the password prompt.</returns>
	private bool _TryReadGenerationModel(out ModelConfiguration? model)
	{
		model = null;
		if(!_Settings._EnableAiSupport) { return true; }

		try
		{
			ModelConfigurationFile file = new(_Settings._ModelFileName, _Settings._GetAiSettingsScope());
			if(!file.Exists) { return true; }

			ModelConfiguration? configuration = null;
			if(file.IsPasswordProtected)
			{
				string? password = ModelSettingsWindow.RequestPassword(this, Path.GetFileName(file.Path), LocalizationExtensions.LookUp, async input =>
				{
					configuration = await Task.Run(() => file.Read(input));
					return true;
				});
				if(password == null) { return false; }
			}
			else { configuration = file.Read(); }

			if(configuration?.GetStatus(true).IsConfigured == true) { model = configuration; }
		}
		catch(Exception ex) when(ex is IOException or InvalidDataException or UnauthorizedAccessException or FormatException or CryptographicException or NotSupportedException)
		{
			// A settings file that could not be opened is treated as an incomplete configuration.
		}

		return true;
	}


	/// <summary>Obtains the configured model and offers to configure it when needed.</summary>
	/// <param name="caption">Command caption.</param>
	/// <returns>Returns the selected model or NULL after cancellation.</returns>
	private ModelConfiguration? _SelectGenerationModel(string caption)
	{
		if(!_TryReadGenerationModel(out ModelConfiguration? model)) { return null; }
		if(model == null)
		{
			string text = _Settings._EnableAiSupport
				? "led:generate.notconfigured".LookUp("AI is not configured in the selected settings. Configure it now?")
				: "led:generate.disabled".LookUp("AI support is disabled. Configure it now?");
			if(ThemedMessageBox.Show(this, text, caption,
									 MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { return null; }

			using _SettingsWindow settings = new(true);
			if(settings.ShowDialog(this) != DialogResult.OK || !_TryReadGenerationModel(out model) || model == null) { return null; }
		}
		return model;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Tools > Generate.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _MenuToolsGenerate_Click(object? sender, EventArgs e)
	{
		if(_Document is not _TableDocument table || !_Commit() || !table.HasSymbols) { return; }
		ModelConfiguration? model = _SelectGenerationModel("led:generate.title".LookUp("Generate Language Table"));
		if(model == null) { return; }

		using _GenerateWindow window = new(new LocaleGenerator(model), table.ToTable());
		if(window.ShowDialog(this) == DialogResult.OK && window._Table is { } result)
		{
			_Program._Context.ShowForm(new _LanguageTableWindow(new _TableDocument(result), this));
		}
	}

	/// <summary>Opens the help folder translation command.</summary>
	/// <param name="sender">Sender.</param>
	/// <param name="e">Event arguments.</param>
	private void _MenuToolsTranslateHelp_Click(object? sender, EventArgs e)
	{
		ModelConfiguration? model = _SelectGenerationModel("led:helptranslate.title".LookUp("Translate Help"));
		if(model == null) { return; }

		using _GenerateWindow window = new(model);
		window.ShowDialog(this);
	}
}
