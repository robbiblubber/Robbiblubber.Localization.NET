namespace Robbiblubber.Localization.Controls;

using Eto.Drawing;

using Robbiblubber.Spellbook.Controls;

using EtoListItem = Eto.Forms.IListItem;
using SpellbookListItem = Robbiblubber.Spellbook.Controls.IListItem;



/// <summary>This class implements a localizable item for themed combo boxes, list boxes, drop-downs and combo boxes.</summary>
/// <remarks>The item is localized when it is created and by <see cref="Localize"/>; the extension methods in
///          <see cref="ControlLocalizationExtensions"/> and <see cref="LocaleProvider"/> localize the items of a control and
///          update the control. The item displays <see cref="Text"/>; as an Eto.Forms list item, its key is the locale symbol.</remarks>
public class LocalizableItem: ILocaleSymbolBearing, ILocalizable, SpellbookListItem, EtoListItem
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="localeSymbol">Locale symbol.</param>
	/// <param name="defaultText">Default text, displayed if the symbol is not defined.</param>
	public LocalizableItem(string localeSymbol, string? defaultText = null): base()
	{
		LocaleSymbol = (localeSymbol ?? string.Empty);
		DefaultText = defaultText;
		Localize();
	}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="localeSymbol">Locale symbol.</param>
	/// <param name="defaultText">Default text, displayed if the symbol is not defined.</param>
	/// <param name="tag">Tag.</param>
	public LocalizableItem(string localeSymbol, string? defaultText, object? tag): this(localeSymbol, defaultText)
	{
		Tag = tag;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public properties                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets or sets the default text, displayed if the symbol is not defined.</summary>
	public string? DefaultText
	{
		get; set;
	}


	/// <summary>Gets or sets the locale symbol.</summary>
	public string LocaleSymbol
	{
		get; set;
	}


	/// <summary>Gets the localized text.</summary>
	public string Text
	{
		get; private set;
	} = string.Empty;


	/// <summary>Gets or sets the detail text, displayed by themed combo boxes.</summary>
	public string? Detail
	{
		get; set;
	}


	/// <summary>Gets or sets the description, displayed by themed combo boxes.</summary>
	public string? Description
	{
		get; set;
	}


	/// <summary>Gets or sets the image, displayed by themed combo boxes.</summary>
	public Image? Image
	{
		get; set;
	}


	/// <summary>Gets or sets the image key, used by themed combo boxes.</summary>
	public string? ImageKey
	{
		get; set;
	}


	/// <summary>Gets or sets the font style, used by themed combo boxes.</summary>
	public FontStyle FontStyle
	{
		get; set;
	} = FontStyle.None;


	/// <summary>Gets or sets the text color, used by themed combo boxes; NULL for the default color.</summary>
	public Color? ForeColor
	{
		get; set;
	}


	/// <summary>Gets or sets the tag.</summary>
	public object? Tag
	{
		get; set;
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IListItem (Spellbook)                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <inheritdoc/>
	string? SpellbookListItem.FilterText
	{
		get { return null; }
	}


	/// <inheritdoc/>
	string? SpellbookListItem.SortText
	{
		get { return null; }
	}


	/// <inheritdoc/>
	string? SpellbookListItem.Category
	{
		get { return null; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] IListItem (Eto.Forms)                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the localized text, or sets the default text and localizes the item.</summary>
	string EtoListItem.Text
	{
		get { return Text; }
		set
		{
			DefaultText = value;
			Localize();
		}
	}


	/// <summary>Gets the locale symbol.</summary>
	string EtoListItem.Key
	{
		get { return LocaleSymbol; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] ILocalizable                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Localizes the item with the texts of the current locale.</summary>
	public virtual void Localize()
	{
		Text = LocaleSymbol.LookUp(DefaultText);
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] object                                                                                                //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Returns a string representation of this instance.</summary>
	/// <returns>Returns the localized text.</returns>
	public override string ToString()
	{
		return Text;
	}
}
