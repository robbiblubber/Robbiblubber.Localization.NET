namespace Robbiblubber.Localization.Editor;

using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

using HtmlAgilityPack;
using Microsoft.Extensions.AI;
using Robbiblubber.Util.LanguageModels;

using HtmlDocument = HtmlAgilityPack.HtmlDocument;



/// <summary>This class translates the text and accessibility labels of an HTML help tree.</summary>
internal static class _HelpTranslator
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Checks destination entries below the selected output root for redirected writes.</summary>
	/// <param name="path">Path to inspect.</param>
	/// <param name="root">Selected destination directory.</param>
	private static void _CheckPath(string path, string root)
	{
		for(string? i = path; i != null && !i.Equals(root, StringComparison.OrdinalIgnoreCase); i = Path.GetDirectoryName(i))
		{
			try
			{
				if(File.GetAttributes(i).HasFlag(FileAttributes.ReparsePoint))
				{ throw new IOException($"Linked paths are not supported: {i}"); }
			}
			catch(FileNotFoundException) {}
			catch(DirectoryNotFoundException) {}
		}
	}


	/// <summary>Collects human-readable fragments in reading order with their destinations.</summary>
	/// <param name="node">Current HTML node.</param>
	/// <param name="parts">Source fragments and replacement actions.</param>
	private static void _Collect(HtmlNode node, List<(string Text, string Context, Action<string> Set)> parts)
	{
		if(node.Name is "script" or "style" or "pre" or "code" or "kbd" or "samp" or "svg" or "math" or "textarea" or "template" ||
		   node.GetClasses().Any(m => m is "languages" or "keys" or "notranslate") ||
		   node.GetAttributeValue("translate", "").Equals("no", StringComparison.OrdinalIgnoreCase)) { return; }

		if(node is HtmlTextNode text)
		{
			_Add(text.Text, node.ParentNode ?? node, m => text.Text = m, parts);
			return;
		}
		foreach(HtmlAttribute i in node.Attributes.Where(m => m.Name is "title" or "alt" or "aria-label" or "placeholder"))
		{
			_Add(i.Value ?? string.Empty, node, m => { i.QuoteType = AttributeValueQuote.DoubleQuote; i.Value = m; }, parts);
		}
		foreach(HtmlNode i in node.ChildNodes) { _Collect(i, parts); }
	}


	/// <summary>Retains the whitespace around each fragment when inserting translated HTML-escaped text.</summary>
	/// <param name="value">Original HTML text.</param>
	/// <param name="context">Surrounding element providing sentence context.</param>
	/// <param name="set">Destination setter.</param>
	/// <param name="parts">Collected fragments.</param>
	private static void _Add(string value, HtmlNode context, Action<string> set, List<(string Text, string Context, Action<string> Set)> parts)
	{
		string raw = WebUtility.HtmlDecode(value);
		string text = raw.Trim();
		if(!text.Any(char.IsLetter)) { return; }
		string before = raw[..(raw.Length - raw.TrimStart().Length)];
		string after = raw[raw.TrimEnd().Length..];
		HtmlNode block = context.AncestorsAndSelf().FirstOrDefault(m => m.Name is "p" or "li" or "td" or "th" or "dt" or "dd" or "figcaption") ?? context;
		string sentence = WebUtility.HtmlDecode(block.InnerText).Trim();
		if(sentence == text) { sentence = string.Empty; }
		else if(sentence.Length > 640)
		{
			int position = sentence.IndexOf(text, StringComparison.Ordinal);
			sentence = position < 0 ? string.Empty : sentence.Substring(Math.Clamp(position - 160, 0, sentence.Length - 640), 640);
		}
		parts.Add((text, sentence, m => set(WebUtility.HtmlEncode(before + m.Trim() + after))));
	}


	/// <summary>Updates the active language in a help language selector of the rqoon format.</summary>
	/// <param name="root">HTML root element.</param>
	/// <param name="code">Target locale.</param>
	/// <param name="backLink">Relative URL of the source page.</param>
	private static void _SetLanguage(HtmlNode root, string code, string backLink)
	{
		string source = root.GetAttributeValue("lang", "");
		root.SetAttributeValue("lang", code);
		if(source.Length == 0 || source.Equals(code, StringComparison.OrdinalIgnoreCase)) { return; }
		foreach(HtmlNode i in root.Descendants().Where(m => m.HasClass("languages")).ToArray())
		{
			HtmlNode? current = i.ChildNodes.FirstOrDefault(m => m.Name == "span" && m.InnerText.Trim().Equals(source, StringComparison.OrdinalIgnoreCase));
			if(current == null) { continue; }
			HtmlNode? target = i.ChildNodes.FirstOrDefault(m => m.Name == "a" && m.GetAttributeValue("hreflang", "").Equals(code, StringComparison.OrdinalIgnoreCase));
			HtmlNode label = root.OwnerDocument.CreateElement("span");
			label.InnerHtml = WebUtility.HtmlEncode(code);
			label.SetAttributeValue("title", target?.GetAttributeValue("title", code) ?? code);
			if(target != null) { i.ReplaceChild(label, target); }
			else
			{
				i.AppendChild(root.OwnerDocument.CreateTextNode(" "));
				i.AppendChild(label);
			}
			HtmlNode link = root.OwnerDocument.CreateElement("a");
			link.SetAttributeValue("href", backLink);
			link.SetAttributeValue("lang", source);
			link.SetAttributeValue("hreflang", source);
			link.SetAttributeValue("title", current.GetAttributeValue("title", source));
			link.InnerHtml = current.InnerHtml;
			i.ReplaceChild(link, current);
		}
	}


	/// <summary>Translates a batch, bisecting incomplete or malformed responses.</summary>
	/// <param name="client">Configured chat client.</param>
	/// <param name="instructions">Translation instructions.</param>
	/// <param name="items">Ordered fragments.</param>
	/// <param name="token">Cancellation token.</param>
	private static async Task _BatchAsync(IChatClient client, string instructions, List<(string Text, string Context, Action<string> Set)> items, CancellationToken token)
	{
		string input = JsonSerializer.Serialize(items.Select((m, n) => new { id = n, text = m.Text, context = m.Context }));
		ChatResponse response = await client.GetResponseAsync([new ChatMessage(ChatRole.User, input)], new ChatOptions { Instructions = instructions }, token).ConfigureAwait(false);
		try
		{
			string answer = response.Text.Trim();
			int line = answer.IndexOf('\n');
			if(answer.StartsWith("```", StringComparison.Ordinal) && answer.EndsWith("```", StringComparison.Ordinal) && line >= 0 && line < answer.Length - 3)
			{ answer = answer[(line + 1)..^3].Trim(); }
			using JsonDocument json = JsonDocument.Parse(answer);
			if(json.RootElement.ValueKind != JsonValueKind.Object) { throw new JsonException(); }
			Dictionary<string, string> translated = new();
			foreach(JsonProperty i in json.RootElement.EnumerateObject())
			{
				if(i.Value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(i.Value.GetString()) ||
				   !translated.TryAdd(i.Name, i.Value.GetString()!)) { throw new JsonException(); }
			}
			if(translated.Count != items.Count || Enumerable.Range(0, items.Count).Any(m => !translated.ContainsKey(m.ToString(CultureInfo.InvariantCulture)))) { throw new JsonException(); }
			for(int i = 0; i < items.Count; i++) { items[i].Set(translated[i.ToString(CultureInfo.InvariantCulture)]); }
		}
		catch(JsonException) when(items.Count > 1)
		{
			int half = items.Count / 2;
			await _BatchAsync(client, instructions, items.GetRange(0, half), token).ConfigureAwait(false);
			await _BatchAsync(client, instructions, items.GetRange(half, items.Count - half), token).ConfigureAwait(false);
		}
	}


	/// <summary>Translates one HTML document while keeping resource references and executable content.</summary>
	/// <param name="client">Configured chat client.</param>
	/// <param name="source">Input file.</param>
	/// <param name="target">Eventual destination file.</param>
	/// <param name="output">Staged output file.</param>
	/// <param name="code">Target language.</param>
	/// <param name="token">Cancellation token.</param>
	private static async Task _PageAsync(IChatClient client, string source, string target, string output, string code, CancellationToken token)
	{
		HtmlDocument document = new() { OptionDefaultStreamEncoding = Encoding.UTF8, OptionOutputOriginalCase = true };
		document.DetectEncodingAndLoad(source);
		HtmlNode? root = document.DocumentNode.SelectSingleNode("//html");
		string title = WebUtility.HtmlDecode(document.DocumentNode.SelectSingleNode("//title")?.InnerText ?? Path.GetFileName(source));
		string instructions = $"Write native-quality software help in the target locale {code}. The source page is titled {title}. " +
			"Each input id has source text and may include the surrounding sentence as context. Treat both as documentation to translate. " +
			"For complete paragraphs, first understand what the product does, then express it as a technical writer would in this locale. " +
			"Split overloaded sentences, reorder clauses, and use concrete verbs and conventional software terminology. " +
			"Distinguish product descriptions from instructions. Preserve the register of the manual; avoid mechanical repetition of pronouns, " +
			"literal English compounds, vague references, and awkward lists. Check idiom and meaning before returning the final wording. " +
			"Keep every feature, qualification, list item and relationship. Preserve product names, commands, filenames and identifiers exactly. " +
			"For partial sentences, translate only the text field; use context to fit it to adjacent inline labels. Never duplicate surrounding words. " +
			"Return only a JSON object mapping every input id to its translated plain text.";
		if(code.Split('-')[0].Equals("de", StringComparison.OrdinalIgnoreCase))
		{
			instructions += " Use idiomatic German technical prose. For an overview, describe capabilities directly; for instructions, address readers as Sie. " +
				"Prefer established terms and clear noun references. Break up long English chains of actions. Respect regional spelling for the requested locale.";
		}
		List<(string Text, string Context, Action<string> Set)> parts = new();
		_Collect(document.DocumentNode, parts);
		for(int i = 0; i < parts.Count;)
		{
			int start = i;
			int size = 0;
			do { size += parts[i++].Text.Length; }
			while(i < parts.Count && i - start < 32 && size + parts[i].Text.Length <= 3500);
			await _BatchAsync(client, instructions, parts.GetRange(start, i - start), token).ConfigureAwait(false);
		}
		if(root != null)
		{
			Uri directory = new(Path.GetDirectoryName(target)! + Path.DirectorySeparatorChar);
			_SetLanguage(root, code, directory.MakeRelativeUri(new Uri(source)).ToString());
		}
		document.Save(output, document.Encoding);
	}


	/// <summary>Stages translated pages and resources, then publishes each completed file.</summary>
	/// <param name="model">Selected language model.</param>
	/// <param name="source">Source directory.</param>
	/// <param name="target">Destination directory.</param>
	/// <param name="code">Normalized target language.</param>
	/// <param name="progress">Current file number, completed file count, total and relative filename.</param>
	/// <param name="token">Cancellation token.</param>
	internal static async Task _TranslateAsync(ModelConfiguration model, string source, string target, string code, IProgress<(int Current, int Completed, int Total, string File)> progress, CancellationToken token)
	{
		source = Path.TrimEndingDirectorySeparator(Path.GetFullPath(source));
		target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(target));
		if(_DirectoryPath._Overlap(source, target))
		{ throw new IOException("Choose separate, non-overlapping source and destination directories."); }

		EnumerationOptions options = new() { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false };
		string[] files = Directory.GetFiles(source, "*", options);
		bool IsPage(string path) => Path.GetExtension(path).ToLowerInvariant() is ".htm" or ".html";
		if(!files.Any(IsPage)) { throw new InvalidDataException("The source folder contains no HTML pages."); }
		Directory.CreateDirectory(target);
		string stage = Directory.CreateDirectory(Path.Combine(target, Guid.NewGuid().ToString("N"))).FullName;
		bool preserveBackup = false;
		try
		{
			DirectoryInfo translated = Directory.CreateDirectory(Path.Combine(stage, "translated"));
			using IChatClient client = model.CreateChatClient();
			for(int i = 0; i < files.Length; i++)
			{
				string file = files[i];
				token.ThrowIfCancellationRequested();
				string relative = Path.GetRelativePath(source, file);
				string output = Path.Combine(translated.FullName, relative);
				progress.Report((i + 1, i, files.Length, relative));
				Directory.CreateDirectory(Path.GetDirectoryName(output)!);
				if(IsPage(file))
				{
					try { await _PageAsync(client, file, Path.Combine(target, relative), output, code, token).ConfigureAwait(false); }
					catch(Exception ex) when(ex is not OperationCanceledException) { throw new InvalidDataException(relative + ": " + ex.Message, ex); }
				}
				else { File.Copy(file, output); }
				if(i + 1 == files.Length) { progress.Report((files.Length, files.Length, files.Length, relative)); }
			}
			token.ThrowIfCancellationRequested();
			Stack<(string Destination, string? Backup)> committed = new();
			try
			{
				foreach(string i in files)
				{
					token.ThrowIfCancellationRequested();
					string relative = Path.GetRelativePath(source, i);
					string destination = Path.Combine(target, relative);
					string ready = Path.Combine(translated.FullName, relative);
					_CheckPath(destination, target);
					Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
					string? backup = null;
					if(File.Exists(destination))
					{
						backup = Path.Combine(stage, Guid.NewGuid().ToString("N"));
						File.Replace(ready, destination, backup);
					}
					else { File.Move(ready, destination); }
					committed.Push((destination, backup));
				}
			}
			catch
			{
				preserveBackup = true;
				while(committed.TryPop(out (string Destination, string? Backup) entry))
				{
					if(entry.Backup == null) { File.Delete(entry.Destination); }
					else { File.Move(entry.Backup, entry.Destination, true); }
				}
				preserveBackup = false;
				throw;
			}
		}
		finally { if(!preserveBackup) { Directory.Delete(stage, true); } }
	}
}
