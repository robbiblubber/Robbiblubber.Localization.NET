namespace Robbiblubber.Localization.Controls.UnitTests.Provider;

using Eto.Forms;

using NUnit.Framework;

using Robbiblubber.Localization.Controls;
using Robbiblubber.Spellbook.Controls;

using Accessibility = Robbiblubber.Spellbook.Controls.Accessibility;



/// <summary>This class tests the <see cref="LocaleProvider"/> class.</summary>
[TestFixture][NonParallelizable]
public class LocaleProviderTests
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

	/// <summary>A new provider has the documented default values.</summary>
	[Test]
	public void HasDefaults()
	{
		using LocaleProvider provider = new();

		Assert.That(provider.Root, Is.Null);
		Assert.That(provider.AutoUpdate, Is.True);
		Assert.That(provider.LocalizeItems, Is.True);
		Assert.That(provider.ApplyRightToLeft, Is.True);
	}


	/// <summary>Texts, titles, tool tips and accessible names are localized; the first text is the default text.</summary>
	[Test]
	public void LocalizesTexts()
	{
		TestPlatform.Run(() =>
		{
			Button button = new() { Text = "Default" };
			using Form form = new() { Title = "Window", Content = button };
			using LocaleProvider provider = new(form);
			int count = 0;

			provider.Localized += (sender, e) => { count++; };
			provider.SetLocaleSymbol(form, "app:title");
			provider.SetLocaleSymbol(button, "app:save");
			provider.SetToolTipLocaleSymbol(button, "app:tip");
			provider.SetAccessibleNameLocaleSymbol(button, "app:name");

			Assert.That(provider.GetLocaleSymbol(button), Is.EqualTo("app:save"));
			Assert.That(provider.GetLocaleSymbol(new Label()), Is.Empty);

			_Locales.Select("de");
			count = 0;
			provider.Localize();
			Assert.That(form.Title, Is.EqualTo("Titel"));
			Assert.That(button.Text, Is.EqualTo("Speichern"));
			Assert.That(button.ToolTip, Is.EqualTo("Kurzinfo"));
			Assert.That(Accessibility.GetName(button), Is.EqualTo("Name DE"));
			Assert.That(count, Is.EqualTo(1));

			provider.SetLocaleSymbol(button, null);
			Assert.That(provider.GetLocaleSymbol(button), Is.Empty);
		});
	}


	/// <summary>With AutoUpdate, the provider follows changes of the current locale.</summary>
	[Test]
	public void FollowsLocaleChanges()
	{
		TestPlatform.Run(() =>
		{
			Label label = new() { Text = "Default" };
			using Form form = new() { Content = label };
			using LocaleProvider provider = new(form);

			provider.SetLocaleSymbol(label, "app:save");
			_Locales.Select("en");
			provider.Localize();
			Assert.That(label.Text, Is.EqualTo("Save"));

			_Locales.Select("de");
			Assert.That(label.Text, Is.EqualTo("Speichern"));

			provider.AutoUpdate = false;
			_Locales.Select("en");
			Assert.That(label.Text, Is.EqualTo("Speichern"));
		});
	}


	/// <summary>Right-to-left locales lay out the window from right to left; left-to-right locales restore the inherited
	///          direction.</summary>
	[Test]
	public void AppliesReadingDirection()
	{
		TestPlatform.Run(() =>
		{
			Label label = new() { Text = "Default" };
			using Form form = new() { Content = label };
			using LocaleProvider provider = new(form);

			provider.SetLocaleSymbol(label, "app:save");

			_Locales.Select("ar");
			provider.Localize();
			Assert.That(TextDirection.Get(form), Is.EqualTo(TextFlow.RIGHT_TO_LEFT));
			Assert.That(TextDirection.IsRightToLeft(label), Is.True);

			_Locales.Select("de");
			Assert.That(TextDirection.Get(form), Is.EqualTo(TextFlow.INHERIT));

			_Locales.Select("ar");
			provider.ApplyRightToLeft = false;
			Assert.That(TextDirection.Get(form), Is.EqualTo(TextFlow.INHERIT));
		});
	}


	/// <summary>NULL objects are rejected.</summary>
	[Test]
	public void RejectsNull()
	{
		using LocaleProvider provider = new();

		Assert.Throws<ArgumentNullException>(() => provider.SetLocaleSymbol(null!, "app:save"));
		Assert.Throws<ArgumentNullException>(() => provider.GetLocaleSymbol(null!));
	}
}
