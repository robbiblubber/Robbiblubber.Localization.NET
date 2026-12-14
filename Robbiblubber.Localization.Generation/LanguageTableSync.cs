namespace Robbiblubber.Localization.Generation;

using Robbiblubber.Localization.Definition;



/// <summary>Plans incremental translation of a full language table.</summary>
public static class LanguageTableSync
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Builds a source table containing missing symbols and explicitly selected replacements.</summary>
	/// <param name="source">Complete source table.</param>
	/// <param name="target">Current target table, or null for a new translation.</param>
	/// <param name="refresh">Symbols selected for retranslation.</param>
	/// <returns>Returns the source metadata and pending entries in source order.</returns>
	public static LanguageTable Plan(LanguageTable source, LanguageTable? target, IEnumerable<string>? refresh = null)
	{
		HashSet<string> existing = target?.Entries.Select(entry => entry.Symbol).ToHashSet(StringComparer.Ordinal) ?? [];
		HashSet<string> requested = refresh?.ToHashSet(StringComparer.Ordinal) ?? [];
		LanguageTable pending = new() { Key = source.Key, LocaleKey = source.LocaleKey, Name = source.Name,
										Version = source.Version, Author = source.Author };
		pending.Prefixes.AddRange(source.Prefixes);
		foreach(var group in source.Entries.Where(entry => !string.IsNullOrWhiteSpace(entry.Symbol))
										   .GroupBy(entry => entry.Symbol, StringComparer.Ordinal))
		{
			if(requested.Remove(group.Key) || !existing.Contains(group.Key)) { pending.Entries.Add(group.Last()); }
		}
		if(requested.Count > 0) { throw new ArgumentException("Unknown source symbols: " + string.Join(", ", requested)); }
		return pending;
	}


	/// <summary>Merges successful translations and retains previous values for failed symbols.</summary>
	/// <param name="target">Existing destination table or null when creating a table.</param>
	/// <param name="generated">Translation of the planned source entries.</param>
	/// <param name="untranslated">Symbols for which the generator returned a fallback.</param>
	/// <returns>Returns the destination with successful entries applied.</returns>
	public static LanguageTable Merge(LanguageTable? target, LanguageTable generated, IEnumerable<string> untranslated)
	{
		HashSet<string> failed = untranslated.ToHashSet(StringComparer.Ordinal);
		generated.Entries.RemoveAll(entry => failed.Contains(entry.Symbol));
		if(target == null) { return generated; }

		HashSet<string> updated = generated.Entries.Select(entry => entry.Symbol).ToHashSet(StringComparer.Ordinal);
		target.Entries.RemoveAll(entry => updated.Contains(entry.Symbol));
		target.Entries.AddRange(generated.Entries);
		return target;
	}
}
