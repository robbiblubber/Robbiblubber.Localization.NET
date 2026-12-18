namespace Robbiblubber.Localization.Controls.UnitTests.Items;

using Eto.Forms;

using NUnit.Framework;

using Robbiblubber.Localization.Controls;



/// <summary>This class tests the <see cref="LocalizableItem"/> class and the localization of list controls.</summary>
[TestFixture][NonParallelizable]
public class LocalizableItemTests
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private members                                                                                                  //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Test locales.</summary>
	private _TestLocales _Locales = null!;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public methods                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Creates the test locales.</summary>
	[SetUp]
	public void SetUp()
	{
		_Locales = new();
	}


	/// <summary>Deletes the test locales.</summary>
	[TearDown]
	public void TearDown()
	{
		_Locales.Dispose();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>An item shows the text of the current locale, or its default text if the locale has none.</summary>
	[Test]
	public void LocalizesItems()
	{
		LocalizableItem item = new("app:item", "Default", 42);

		Assert.That(item.Text, Is.EqualTo("Item"));
		Assert.That(new LocalizableItem("app:missing", "Default").Text, Is.EqualTo("Default"));
		Assert.That(item.DefaultText, Is.EqualTo("Default"));
		Assert.That(item.LocaleSymbol, Is.EqualTo("app:item"));
		Assert.That(item.Tag, Is.EqualTo(42));

		_Locales.Select("de");
		item.Localize();
		Assert.That(item.Text, Is.EqualTo("Eintrag"));
		Assert.That(item.ToString(), Is.EqualTo("Eintrag"));
	}


	/// <summary>Localizing a list box keeps the items and the selection.</summary>
	[Test]
	public void LocalizesListBoxes()
	{
		TestPlatform.Run(() =>
		{
			LocalizableItem item = new("app:item", "Default");
			LocalizableItem other = new("app:save", "Default");
			ListBox list = new();

			list.Items.Add(item);
			list.Items.Add(other);
			list.SelectedIndex = 1;

			_Locales.Select("de");
			list.Localize();

			Assert.That(list.Items, Has.Count.EqualTo(2));
			Assert.That(list.SelectedIndex, Is.EqualTo(1));
			Assert.That(item.Text, Is.EqualTo("Eintrag"));
			Assert.That(other.Text, Is.EqualTo("Speichern"));
		});
	}
}
