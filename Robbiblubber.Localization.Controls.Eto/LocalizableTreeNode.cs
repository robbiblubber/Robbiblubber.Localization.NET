namespace Robbiblubber.Localization.Controls;

using Eto.Drawing;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class implements a localizable node for themed tree views.</summary>
/// <remarks>The node is localized when it is created and by <see cref="Localize"/>. If no default text is set, the text the node
///          has when it is localized for the first time becomes the default text.</remarks>
public class LocalizableTreeNode: ThemedTreeNode, ILocaleSymbolBearing, ILocalizable
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Determines if the default text has been determined.</summary>
	private bool _Captured = false;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// constructors                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a new instance of this class.</summary>
	public LocalizableTreeNode(): this(string.Empty)
	{}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="localeSymbol">Locale symbol.</param>
	/// <param name="defaultText">Default text, displayed if the symbol is not defined.</param>
	public LocalizableTreeNode(string localeSymbol, string? defaultText = null): base(defaultText ?? string.Empty)
	{
		LocaleSymbol = (localeSymbol ?? string.Empty);
		DefaultText = defaultText;
		Localize();
	}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="localeSymbol">Locale symbol.</param>
	/// <param name="defaultText">Default text, displayed if the symbol is not defined.</param>
	/// <param name="imageKey">Key of the image in <see cref="ThemedTreeView.Images"/>.</param>
	public LocalizableTreeNode(string localeSymbol, string? defaultText, string? imageKey): this(localeSymbol, defaultText)
	{
		ImageKey = imageKey;
	}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="localeSymbol">Locale symbol.</param>
	/// <param name="defaultText">Default text, displayed if the symbol is not defined.</param>
	/// <param name="image">Image.</param>
	public LocalizableTreeNode(string localeSymbol, string? defaultText, Image? image): this(localeSymbol, defaultText)
	{
		Image = image;
	}


	/// <summary>Creates a new instance of this class.</summary>
	/// <param name="localeSymbol">Locale symbol.</param>
	/// <param name="defaultText">Default text, displayed if the symbol is not defined.</param>
	/// <param name="children">Child nodes.</param>
	public LocalizableTreeNode(string localeSymbol, string? defaultText, params ThemedTreeNode[] children): this(localeSymbol, defaultText)
	{
		foreach(ThemedTreeNode i in children) { Nodes.Add(i); }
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



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [interface] ILocalizable                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Localizes the node with the texts of the current locale.</summary>
	/// <remarks>Child nodes are not localized; <see cref="ControlLocalizationExtensions.Localize(ThemedTreeView)"/> localizes all
	///          nodes of a tree view.</remarks>
	public virtual void Localize()
	{
		if(LocaleSymbol.Length == 0) { return; }

		if(!_Captured)
		{
			if((DefaultText is null) && (!string.IsNullOrEmpty(Text))) { DefaultText = Text; }
			_Captured = true;
		}

		string text = LocaleSymbol.LookUp(DefaultText);
		if(Text != text) { Text = text; }
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// [override] ThemedTreeNode                                                                                        //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates a copy of the node and its child nodes.</summary>
	/// <returns>Returns a localizable copy of the node.</returns>
	public override ThemedTreeNode Clone()
	{
		LocalizableTreeNode rval = new()
		{
			LocaleSymbol = LocaleSymbol,
			DefaultText = DefaultText,
			_Captured = _Captured,
			Text = Text,
			Detail = Detail,
			Image = Image,
			ImageKey = ImageKey,
			ExpandedImage = ExpandedImage,
			FontStyle = FontStyle,
			ForeColor = ForeColor,
			LoadOnDemand = (LoadOnDemand && (Nodes.Count == 0)),
			ShowCheckBox = ShowCheckBox,
			Checked = Checked,
			IsExpanded = IsExpanded,
			Name = Name,
			Tag = Tag,
			ToolTip = ToolTip
		};
		foreach(ThemedTreeNode i in Nodes) { rval.Nodes.Add(i.Clone()); }

		return rval;
	}
}
