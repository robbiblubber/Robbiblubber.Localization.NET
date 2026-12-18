namespace Robbiblubber.Localization.Controls.UnitTests;

using Robbiblubber.Localization.Definition;

using System.IO;



/// <summary>This class writes locales and language tables to a temporary directory and uses it as the only localization
///          source.</summary>
/// <remarks>The data defines the locales <c>en</c> (default), <c>de</c> and <c>ar</c> (right to left) with texts for the prefixes
///          <c>app</c> and <c>spellbook</c>.</remarks>
internal sealed class _TestLocales: IDisposable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public _TestLocales()
	{
		Locale._Reset();
		Directory.CreateDirectory(Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "loc-eto-tests-" + Guid.NewGuid().ToString("N")));

		new LocaleDefinition() { Key = "en", Name = "English", IsDefault = true }.Save(_File("en.locale"));
		new LocaleDefinition() { Key = "de", Name = "Deutsch" }.Save(_File("de.locale"));
		new LocaleDefinition() { Key = "ar", Name = "Arabic", RightToLeft = true }.Save(_File("ar.locale"));

		_WriteTable("app.en.ltab", "en", "app", ("save", "Save"), ("tip", "Tool tip"), ("name", "Name"), ("title", "Title"), ("item", "Item"));
		_WriteTable("app.de.ltab", "de", "app", ("save", "Speichern"), ("tip", "Kurzinfo"), ("name", "Name DE"), ("title", "Titel"), ("item", "Eintrag"));
		_WriteTable("app.ar.ltab", "ar", "app", ("save", "حفظ"));
		_WriteTable("spellbook.de.ltab", "de", "spellbook", ("msgbox.yes", "&Ja"), ("eto.quit", "Beenden"));

		Locale.Sources.Set(new DirectoryLocalizationSource(Path));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the directory path.</summary>
	public string Path
	{
		get;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private methods                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets a path in the directory.</summary>
	/// <param name="name">File name.</param>
	/// <returns>Returns the full path.</returns>
	private string _File(string name)
	{
		return System.IO.Path.Combine(Path, name);
	}


	/// <summary>Writes a language table.</summary>
	/// <param name="fileName">File name.</param>
	/// <param name="localeKey">Locale key.</param>
	/// <param name="prefix">Prefix.</param>
	/// <param name="entries">Entries as pairs of symbol and text.</param>
	private void _WriteTable(string fileName, string localeKey, string prefix, params (string Symbol, string Text)[] entries)
	{
		LanguageTable table = new() { Key = fileName, LocaleKey = localeKey, Name = fileName };

		table.Prefixes.Add(prefix);
		foreach((string Symbol, string Text) i in entries) { table.Entries.Add(new(i.Symbol, i.Text)); }
		table.Save(_File(fileName));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Sets the current locale.</summary>
	/// <param name="key">Locale key.</param>
	public void Select(string key)
	{
		Locale.Current = Locale.Locales[key];
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IDisposable                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Resets the locales and deletes the directory.</summary>
	public void Dispose()
	{
		Locale._Reset();
		try
		{
			if(Directory.Exists(Path)) { Directory.Delete(Path, true); }
		}
		catch(IOException) {}
	}
}
