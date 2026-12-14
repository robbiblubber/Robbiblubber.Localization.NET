namespace Robbiblubber.Localization.Cli;

using SHA256 = System.Security.Cryptography.SHA256;
using System.Text;
using Robbiblubber.Spellbook;
using Robbiblubber.Localization.Definition;
using Robbiblubber.Localization.Generation;
using Robbiblubber.Util.LanguageModels;



/// <summary>Lists, synchronizes or regenerates language tables from the command line.</summary>
internal static class _Program
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private constants                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Command syntax.</summary>
	private const string _USAGE = """
		ltab list [<DIR>]
		ltab sync [--dry-run|-D] [--model|-M <FILE>] [--refresh|-R <KEYS>] [--targets|-T] <TARGETS> [<DIR>]
		ltab gen  [--dry-run|-D] [--model|-M <FILE>] [--targets|-T] <TARGETS> [<DIR>]
		DIR defaults to the current directory. Use a quoted filename pattern to filter recursively.
		Separate languages and keys with commas. gen replaces complete target files.
		""";


	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Reads the model configuration on the first translation request.</summary>
	/// <param name="path">Application settings file, or null for shared settings.</param>
	/// <returns>Returns the configured generator.</returns>
	private static LocaleGenerator _OpenModel(string? path)
	{
		ModelConfigurationFile file = new(path ?? "led.models", path == null);
		if(!file.Exists) { throw new FileNotFoundException("Model settings not found: " + file.Path); }
		string? password = file.IsPasswordProtected ? Environment.GetEnvironmentVariable("LTAB_MODEL_PASSWORD") : null;
		if(file.IsPasswordProtected && string.IsNullOrEmpty(password))
		{
			throw new InvalidOperationException("Set LTAB_MODEL_PASSWORD for the protected model settings.");
		}
		return new LocaleGenerator(file.Read(password));
	}


	/// <summary>Publishes the result if the target still matches the version used for planning.</summary>
	/// <param name="path">Absolute destination path.</param>
	/// <param name="original">Original bytes or null for a new file.</param>
	/// <param name="table">Completed result.</param>
	/// <param name="inherited">Fingerprint of inherited symbols for a patch.</param>
	private static void _Save(string path, byte[]? original, LanguageTable table, string? inherited)
	{
		string identity = OperatingSystem.IsWindows() ? path.ToUpperInvariant() : path;
		using Mutex mutex = new(false, "ltab-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity))));
		try { mutex.WaitOne(); }
		catch(AbandonedMutexException) { /* The preceding writer exited. Check the current bytes below. */ }
		try
		{
			if(original == null ? File.Exists(path) : !File.ReadAllBytes(path).AsSpan().SequenceEqual(original))
			{
				throw new IOException("Target changed during translation. Run sync again.");
			}
			DdnElement document = table.ToDdn();
			if(inherited != null) { document.Set("header/inherited-hash", inherited); }
			document.Save(path);
		}
		finally { mutex.ReleaseMutex(); }
	}


	/// <summary>Identifies the set of missing symbols already reviewed for inheritance.</summary>
	/// <param name="missing">Symbols absent from a regional patch.</param>
	/// <returns>Returns an order-independent fingerprint.</returns>
	private static string _Fingerprint(LanguageTable missing)
	{
		string[] symbols = missing.Entries.Select(entry => entry.Symbol).Order(StringComparer.Ordinal).ToArray();
		return Convert.ToHexString(SHA256.HashData(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(symbols)));
	}


	/// <summary>Adapts language-specific table keys such as sample.en.</summary>
	/// <param name="source">Table providing the key convention.</param>
	/// <param name="code">Destination language.</param>
	/// <returns>Returns the shared or locale-specific destination key.</returns>
	private static string _TargetKey(LanguageTable source, string code)
	{
		string suffix = "." + source.LocaleKey;
		return source.Key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ? source.Key[..^suffix.Length] + "." + code : source.Key;
	}


	/// <summary>Updates one destination from the selected full table or regional base.</summary>
	/// <param name="source">Effective source table.</param>
	/// <param name="path">Destination path.</param>
	/// <param name="code">Target locale.</param>
	/// <param name="options">Command options.</param>
	/// <param name="model">Model initialized on demand.</param>
	/// <returns>Returns the resulting table, or a projected table during preview.</returns>
	private static async Task<LanguageTable> _Translate(LanguageTable source, string path, string code, _Options options,
													   Lazy<LocaleGenerator> model)
	{
		byte[]? original;
		try { original = File.ReadAllBytes(path); }
		catch(FileNotFoundException) { original = null; }
		using MemoryStream? input = original == null ? null : new MemoryStream(original);
		DdnElement? existing = input == null ? null : Ddn.Open(input);
		LanguageTable? target = existing == null ? null : LanguageTable.FromDdn(existing);
		if(target != null && (!code.Equals(target.LocaleKey, StringComparison.OrdinalIgnoreCase) || (target.Key != source.Key && target.Key != _TargetKey(source, code))))
		{
			throw new InvalidDataException("Unexpected target language or table key.");
		}

		bool patch = LocaleGenerator.CanCreatePatch(source.LocaleKey, code);
		if(!patch && existing?["header/inherited-hash"].Value is { Length: > 0 })
		{
			throw new InvalidDataException("Regional patch requires its base table.");
		}
		string destinationKey = target?.Key ?? _TargetKey(source, code);
		if(options.Command == "gen") { target = null; }
		string[] refresh = source.Entries.Select(entry => entry.Symbol).Where(options.Refresh.Contains).ToArray();
		LanguageTable pending = LanguageTableSync.Plan(source, target);
		if(patch && target != null && existing!["header/inherited-hash"].Value == _Fingerprint(pending))
		{
			pending.Entries.Clear();
		}
		if(refresh.Length > 0)
		{
			HashSet<string> include = pending.Entries.Select(entry => entry.Symbol).ToHashSet(StringComparer.Ordinal);
			include.UnionWith(refresh);
			pending = LanguageTableSync.Plan(source, null);
			pending.Entries.RemoveAll(entry => !include.Contains(entry.Symbol));
		}

		pending.Key = destinationKey;
		string action = original == null ? "create" : target == null ? "replace" : "sync";
		Console.WriteLine($"{path}: {action}{(patch ? " patch" : "")}, {pending.Entries.Count} pending");
		if(target != null && pending.Entries.Count == 0) { return target; }
		if(options.DryRun || pending.Entries.Count == 0)
		{
			pending.LocaleKey = code;
			if(!options.DryRun) { _Save(path, original, pending, null); }
			return LanguageTableSync.Merge(target, pending, []);
		}

		var result = await model.Value.CreateWithReport(pending, code, patch);
		if(result.Untranslated.Count > 0 && (patch || options.Command == "gen"))
		{
			throw new InvalidDataException("Incomplete generation: " + string.Join(", ", result.Untranslated));
		}
		if(patch && target != null)
		{
			// A refreshed override can become identical to the base and disappear from the patch.
			target.Entries.RemoveAll(entry => options.Refresh.Contains(entry.Symbol));
		}
		LanguageTable merged = LanguageTableSync.Merge(target, result.Table, result.Untranslated);
		string? inherited = patch ? _Fingerprint(LanguageTableSync.Plan(source, merged)) : null;
		_Save(path, original, merged, inherited);
		if(result.Untranslated.Count > 0) { throw new InvalidDataException("Untranslated: " + string.Join(", ", result.Untranslated)); }
		return merged;
	}


	/// <summary>Chooses one source per family and resolves base languages before their variants.</summary>
	/// <param name="prefix">Filename prefix including directory and separator.</param>
	/// <param name="tables">Tables selected by the pattern.</param>
	/// <param name="options">Command options.</param>
	/// <param name="model">Shared model for this invocation.</param>
	/// <param name="unknown">Refresh symbols still unmatched across the selection.</param>
	/// <returns>Returns true if every requested destination succeeded.</returns>
	private static async Task<bool> _Process(string prefix, List<LanguageTable> tables, _Options options,
											Lazy<LocaleGenerator> model, HashSet<string> unknown)
	{
		LanguageTable[] candidates = tables.Where(table => !options.Targets.Contains(table.LocaleKey, StringComparer.OrdinalIgnoreCase)
			&& !table.LocaleKey.Contains('-')).ToArray();
		if(candidates.Length == 0 && tables.All(table => options.Targets.Contains(table.LocaleKey, StringComparer.OrdinalIgnoreCase)))
		{
			Console.WriteLine($"{prefix}*: skipped (only target languages selected)");
			return true;
		}
		LanguageTable? source = candidates.SingleOrDefault(table => table.LocaleKey.Equals("en", StringComparison.OrdinalIgnoreCase));
		if(source == null && candidates.Length == 1) { source = candidates[0]; }
		if(source == null && options.Targets.All(code => code.Contains('-')))
		{
			source = candidates.FirstOrDefault(table => options.Targets.All(code => LocaleGenerator.CanCreatePatch(table.LocaleKey, code)));
		}
		if(source == null)
		{
			throw new InvalidDataException("Select one source language with a pattern such as *.en.ltab.");
		}

		bool success = true;
		Dictionary<string, LanguageTable> completed = new(StringComparer.OrdinalIgnoreCase);
		foreach(string code in options.Targets)
		{
			try
			{
				LanguageTable effective = source;
				if(code.Contains('-'))
				{
					string language = code.Split('-')[0];
					if(options.Targets.Contains(language))
					{
						if(!completed.TryGetValue(language, out var generated)) { throw new InvalidDataException("Base generation failed."); }
						effective = generated;
					}
					else
					{
						string path = _Tables.Destination(prefix, language);
						if(File.Exists(path))
						{
							effective = LanguageTable.Load(path);
							if((effective.Key != source.Key && effective.Key != _TargetKey(source, language)) || !effective.LocaleKey.Equals(language, StringComparison.OrdinalIgnoreCase))
							{
								throw new InvalidDataException("Incompatible regional base: " + path);
							}
						}
					}
				}
				unknown.ExceptWith(effective.Entries.Select(entry => entry.Symbol));
				completed[code] = await _Translate(effective, _Tables.Destination(prefix, code), code, options, model);
			}
			catch(Exception ex)
			{
				Console.Error.WriteLine($"{prefix}{code}.ltab: {ex.Message}");
				success = false;
			}
		}
		return success;
	}


	/// <summary>Runs a recursive listing or translation command.</summary>
	/// <param name="args">Command line arguments.</param>
	/// <returns>Returns zero for success, one for invalid arguments or two for incomplete work.</returns>
	private static async Task<int> Main(string[] args)
	{
		if(args is ["--help"] or ["-h"]) { Console.WriteLine(_USAGE); return 0; }
		_Options options;
		try { options = _Options.Parse(args); }
		catch(ArgumentException ex) { Console.Error.WriteLine(ex.Message); Console.Error.WriteLine(_USAGE); return 1; }

		string[] files;
		try { files = _Tables.Find(options.Search); }
		catch(Exception ex) { Console.Error.WriteLine(ex.Message); return 2; }
		if(options.Command == "list")
		{
			foreach(string file in files) { Console.WriteLine(file); }
			return 0;
		}
		if(files.Length == 0) { Console.Error.WriteLine("No matching language tables."); return 2; }

		int status = 0;
		Dictionary<string, List<LanguageTable>> families = new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
		foreach(string file in files)
		{
			try
			{
				LanguageTable table = LanguageTable.Load(file);
				string prefix = _Tables.Prefix(file, table);
				if(!families.TryGetValue(prefix, out var group)) { families.Add(prefix, group = new()); }
				group.Add(table);
			}
			catch(Exception ex) { Console.Error.WriteLine($"{file}: {ex.Message}"); status = 2; }
		}

		Lazy<LocaleGenerator> model = new(() => _OpenModel(options.Model));
		HashSet<string> unknown = new(options.Refresh, StringComparer.Ordinal);
		foreach(var (prefix, tables) in families)
		{
			try
			{
				if(!await _Process(prefix, tables, options, model, unknown)) { status = 2; }
			}
			catch(Exception ex) { Console.Error.WriteLine($"{prefix}*: {ex.Message}"); status = 2; }
		}
		if(unknown.Count > 0) { Console.Error.WriteLine("Unknown refresh keys: " + string.Join(", ", unknown)); return 2; }
		return status;
	}
}
