namespace Robbiblubber.Localization.Editor;

using System.Runtime.Versioning;

using Robbiblubber.Util.LanguageModels;



/// <summary>Holds the pending edits for one AI settings file.</summary>
[SupportedOSPlatform("windows")]
internal sealed class _AiSettingsDraft
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a draft without reading or unlocking the configuration.</summary>
	/// <param name="file">File backing the draft.</param>
	internal _AiSettingsDraft(ModelConfigurationFile file)
	{
		_File = file;
		_Protect = file.IsPasswordProtected;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the selected settings file.</summary>
	internal ModelConfigurationFile _File { get; }


	/// <summary>Gets or sets the loaded or edited model settings.</summary>
	internal ModelConfiguration? _Configuration { get; set; }


	/// <summary>Gets or sets the password verified or chosen in this settings session.</summary>
	internal string? _Password { get; set; }


	/// <summary>Gets or sets whether to write the selected file with a password.</summary>
	internal bool _Protect { get; set; }


	/// <summary>Gets or sets whether the model editor returned edited settings.</summary>
	internal bool _Edited { get; set; }


	/// <summary>Gets whether the settings file needs to be written.</summary>
	internal bool _NeedsWrite => _Edited || _Protect != _File.IsPasswordProtected;
}
