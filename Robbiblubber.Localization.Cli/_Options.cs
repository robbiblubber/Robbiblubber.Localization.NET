namespace Robbiblubber.Localization.Cli;

using Robbiblubber.Localization.Generation;



/// <summary>Command line options for language table discovery and generation.</summary>
internal sealed class _Options
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal properties                                                                                              //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the requested command.</summary>
	internal string Command { get; private set; } = "";

	/// <summary>Gets the search directory, filename or pattern.</summary>
	internal string Search { get; private set; } = ".";

	/// <summary>Gets the optional model file.</summary>
	internal string? Model { get; private set; }

	/// <summary>Gets whether to preview changes.</summary>
	internal bool DryRun { get; private set; }

	/// <summary>Gets the requested languages in dependency order.</summary>
	internal string[] Targets { get; private set; } = [];

	/// <summary>Gets the exact symbols to retranslate.</summary>
	internal HashSet<string> Refresh { get; } = new(StringComparer.Ordinal);


	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Parses positional arguments, long options and short options.</summary>
	/// <param name="args">Command line including the operation.</param>
	/// <returns>Returns validated settings.</returns>
	internal static _Options Parse(string[] args)
	{
		if(args.Length == 0 || args[0] is not ("list" or "sync" or "gen")) { throw new ArgumentException("Expected list, sync or gen."); }
		_Options options = new() { Command = args[0] };
		List<string> positional = new();
		string? targets = null;
		for(int i = 1; i < args.Length; i++)
		{
			string option = args[i];
			if(!option.StartsWith('-')) { positional.Add(option); continue; }
			if(options.Command == "list") { throw new ArgumentException("Unexpected option: " + option); }
			if(option is "--dry-run" or "-D") { options.DryRun = true; continue; }
			if(++i >= args.Length || args[i].StartsWith('-') || string.IsNullOrWhiteSpace(args[i]))
			{
				throw new ArgumentException("Missing value for " + option);
			}
			switch(option)
			{
				case "-M" or "--model" or "--model-file" when options.Model == null:
					options.Model = args[i];
					break;
				case "-T" or "--targets" or "--to" when targets == null:
					targets = args[i];
					break;
				case "-R" or "--refresh" or "--refresh-key" when options.Command == "sync":
					options.Refresh.UnionWith(args[i].Split(',', StringSplitOptions.TrimEntries));
					if(options.Refresh.Contains("")) { throw new ArgumentException("Empty refresh key."); }
					break;
				default: throw new ArgumentException("Invalid or repeated option: " + option);
			}
		}

		if(options.Command != "list")
		{
			if(targets == null)
			{
				if(positional.Count == 0) { throw new ArgumentException("Missing target languages."); }
				targets = positional[0];
				positional.RemoveAt(0);
			}
			options.Targets = targets.Split(',').Select(code => LocaleGenerator.NormalizeLanguageCode(code)
				?? throw new ArgumentException("Invalid language: " + code)).Distinct().OrderBy(code => code.Contains('-')).ToArray();
		}
		if(positional.Count > 1) { throw new ArgumentException("Expected one directory or pattern."); }
		if(positional.Count == 1) { options.Search = positional[0]; }
		return options;
	}
}
