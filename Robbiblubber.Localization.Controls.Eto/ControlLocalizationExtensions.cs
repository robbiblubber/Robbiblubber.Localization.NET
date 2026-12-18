namespace Robbiblubber.Localization.Controls;

using System.Collections;
using System.Collections.Specialized;

using Eto.Forms;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class provides extension methods that localize the items of list, tree and grid controls.</summary>
/// <remarks>Items that implement <see cref="ILocalizable"/> are localized, for example <see cref="LocalizableItem"/> and
///          <see cref="LocalizableTreeNode"/>. The controls keep their items and their selection, and are redrawn.</remarks>
public static class ControlLocalizationExtensions
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Localizes an item.</summary>
	/// <param name="item">Item.</param>
	/// <returns>Returns TRUE if the item is localizable, otherwise returns FALSE.</returns>
	private static bool _Localize(object? item)
	{
		if(item is not ILocalizable l) { return false; }

		l.Localize();
		return true;
	}


	/// <summary>Localizes an item and determines if its display text has changed.</summary>
	/// <param name="item">Item.</param>
	/// <param name="getText">Function that returns the display text of an item.</param>
	/// <returns>Returns TRUE if the item is localizable and its display text has changed, otherwise returns FALSE.</returns>
	private static bool _Localize(object? item, Func<object?, string?> getText)
	{
		if(item is not ILocalizable) { return false; }

		string? before = getText(item);
		_Localize(item);
		return (getText(item) != before);
	}


	/// <summary>Localizes tree nodes and their child nodes.</summary>
	/// <param name="nodes">Tree nodes.</param>
	private static void _Localize(ThemedTreeNodeCollection nodes)
	{
		foreach(ThemedTreeNode i in nodes)
		{
			_Localize(i);
			_Localize(i.Nodes);
		}
	}


	/// <summary>Gets the display text of an item of a list control.</summary>
	/// <param name="listControl">List control.</param>
	/// <param name="item">Item.</param>
	/// <returns>Returns the display text.</returns>
	private static string? _GetItemText(ListControl listControl, object? item)
	{
		if(item is null) { return null; }
		return ((listControl.ItemTextBinding is null) ? item.ToString() : listControl.ItemTextBinding.GetValue(item));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Localizes the nodes of a themed tree view.</summary>
	/// <param name="treeView">Themed tree view.</param>
	/// <exception cref="ArgumentNullException">Thrown when the tree view is NULL.</exception>
	/// <remarks>The nodes, the selection and the expanded state are kept.</remarks>
	public static void Localize(this ThemedTreeView treeView)
	{
		ArgumentNullException.ThrowIfNull(treeView);

		treeView.BeginUpdate();
		try
		{
			_Localize(treeView.Nodes);
		}
		finally { treeView.EndUpdate(); }
	}


	/// <summary>Localizes the items of a themed combo box.</summary>
	/// <param name="comboBox">Themed combo box.</param>
	/// <exception cref="ArgumentNullException">Thrown when the combo box is NULL.</exception>
	/// <remarks>The items and the selection are kept. If the combo box is editable and its text differs from the selected item,
	///          the text is kept as well.</remarks>
	public static void Localize(this ThemedComboBox comboBox)
	{
		ArgumentNullException.ThrowIfNull(comboBox);

		object? selected = comboBox.SelectedItem;
		bool follow = ((selected is not null) && (comboBox.Text == comboBox.GetItemText(selected)));

		for(int i = 0; i < comboBox.Items.Count; i++)
		{
			object item = comboBox.Items[i];
			if(_Localize(item, comboBox.GetItemText)) { comboBox.Items[i] = item; }
		}

		if(follow && (comboBox.SelectedItem == selected))
		{
			string text = comboBox.GetItemText(selected);
			if(comboBox.Text != text) { comboBox.Text = text; }
		}
	}


	/// <summary>Localizes the items of a list control: a list box, drop-down or combo box.</summary>
	/// <param name="listControl">List control.</param>
	/// <exception cref="ArgumentNullException">Thrown when the list control is NULL.</exception>
	/// <remarks>The items and the selection are kept. Items of an observable list, such as <see cref="ListControl.Items"/>, are
	///          replaced in place; other data stores are bound again. If a combo box is editable and its text differs from the
	///          selected item, the text is kept as well.</remarks>
	public static void Localize(this ListControl listControl)
	{
		ArgumentNullException.ThrowIfNull(listControl);
		if(listControl.DataStore is not IEnumerable<object> store) { return; }

		int selected = listControl.SelectedIndex;
		string? text = null;
		if((listControl is ComboBox comboBox) && !comboBox.ReadOnly && (comboBox.Text != _GetItemText(listControl, listControl.SelectedValue)))
		{
			text = comboBox.Text;
		}

		bool changed = false;
		if((store is IList list) && (store is INotifyCollectionChanged) && !list.IsReadOnly && !list.IsFixedSize)
		{
			for(int i = 0; i < list.Count; i++)
			{
				object? item = list[i];
				if(!_Localize(item, m => _GetItemText(listControl, m))) { continue; }

				list[i] = item;
				changed = true;
			}
		}
		else
		{
			foreach(object? i in store) { changed |= _Localize(i, m => _GetItemText(listControl, m)); }

			if(changed)
			{
				listControl.DataStore = null;
				listControl.DataStore = store;
			}
		}

		if(!changed) { return; }
		if(listControl.SelectedIndex != selected) { listControl.SelectedIndex = selected; }
		if((text is not null) && (listControl is ComboBox c) && (c.Text != text)) { c.Text = text; }
	}


	/// <summary>Localizes the items of a grid view.</summary>
	/// <param name="gridView">Grid view.</param>
	/// <exception cref="ArgumentNullException">Thrown when the grid view is NULL.</exception>
	/// <remarks>Items of the data store that implement <see cref="ILocalizable"/> are localized and their rows are reloaded; the
	///          selection is kept. Column headers are localized by <see cref="LocaleProvider"/>.</remarks>
	public static void Localize(this GridView gridView)
	{
		ArgumentNullException.ThrowIfNull(gridView);
		if(gridView.DataStore is not IEnumerable<object> store) { return; }

		List<int> rows = new();
		int n = 0;
		foreach(object? i in store)
		{
			if(_Localize(i)) { rows.Add(n); }
			n++;
		}

		if(rows.Count > 0) { gridView.ReloadData(rows); }
	}
}
