namespace Robbiblubber.Localization.Cli;

using Robbiblubber.Localization.Definition;
using Robbiblubber.Localization.Generation;



/// <summary>Locates related files by directory, name stem and language suffix.</summary>
internal static class _Tables
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Enumerates matching tables in stable order.</summary>
	/// <param name="search">Directory, exact file or filename pattern.</param>
	/// <returns>Returns absolute paths.</returns>
	internal static string[] Find(string search)
	{
		string path = Path.GetFullPath(search);
		if(File.Exists(path)) { return path.EndsWith(".ltab", StringComparison.OrdinalIgnoreCase) ? [path] : []; }
		bool directory = Directory.Exists(path);
		string root = directory ? path : Path.GetDirectoryName(path)!;
		string pattern = directory ? "*.ltab" : Path.GetFileName(path);
		EnumerationOptions options = new()
		{
			RecurseSubdirectories = true, IgnoreInaccessible = false, AttributesToSkip = FileAttributes.ReparsePoint,
			MatchCasing = MatchCasing.CaseInsensitive
		};
		return Directory.EnumerateFiles(root, pattern, options)
						.Where(file => file.EndsWith(".ltab", StringComparison.OrdinalIgnoreCase))
						.OrderBy(file => file, StringComparer.Ordinal).ToArray();
	}


	/// <summary>Determines the name prefix including the separator before the language.</summary>
	/// <param name="path">Source path.</param>
	/// <param name="table">Loaded table.</param>
	/// <returns>Returns the path prefix shared by the translations.</returns>
	internal static string Prefix(string path, LanguageTable table)
	{
		string code = table.LocaleKey;
		string name = Path.GetFileNameWithoutExtension(path);
		if(LocaleGenerator.NormalizeLanguageCode(code) == null || !name.EndsWith(code, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidDataException("Expected the header language at the end of the filename.");
		}
		int length = name.Length - code.Length;
		if(length > 0 && name[length - 1] is not ('.' or '-')) { throw new InvalidDataException("Expected . or - before the language."); }
		return path[..^(code.Length + ".ltab".Length)];
	}


	/// <summary>Resolves existing spelling, including regional suffixes such as de-BAR.</summary>
	/// <param name="prefix">Full path up to the language.</param>
	/// <param name="code">Normalized target code.</param>
	/// <returns>Returns the existing path or canonical new path.</returns>
	internal static string Destination(string prefix, string code)
	{
		string path = prefix + code + ".ltab";
		string[] matches = Directory.EnumerateFiles(Path.GetDirectoryName(path)!)
			.Where(file => file.Equals(path, StringComparison.OrdinalIgnoreCase)).ToArray();
		if(matches.Length > 1) { throw new InvalidDataException("Ambiguous target: " + path); }
		return matches.SingleOrDefault() ?? path;
	}
}
