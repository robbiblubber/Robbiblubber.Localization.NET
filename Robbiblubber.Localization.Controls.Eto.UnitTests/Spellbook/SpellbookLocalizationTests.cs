namespace Robbiblubber.Localization.Controls.UnitTests.Spellbook;

using NUnit.Framework;

using Robbiblubber.Localization.Controls;
using Robbiblubber.Spellbook.Controls;



/// <summary>This class tests the <see cref="SpellbookLocalization"/> class.</summary>
[TestFixture][NonParallelizable]
public class SpellbookLocalizationTests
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


	/// <summary>Ends the localization and deletes the test locales.</summary>
	[TearDown]
	public void TearDown()
	{
		TestPlatform.Run(() =>
		{
			SpellbookLocalization.Disable();
			TextDirection.Default = TextFlow.LEFT_TO_RIGHT;
		});
		_Locales.Dispose();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// test methods                                                                                                     //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Texts of Eto.Forms are mapped to symbols without mnemonics and punctuation.</summary>
	[Test]
	public void MapsEtoTexts()
	{
		Assert.That(SpellbookLocalization._GetEtoSymbol("&Yes"), Is.EqualTo("spellbook:eto.yes"));
		Assert.That(SpellbookLocalization._GetEtoSymbol("Quit"), Is.EqualTo("spellbook:eto.quit"));
		Assert.That(SpellbookLocalization._GetEtoSymbol("Hide Others..."), Is.EqualTo("spellbook:eto.hide_others"));
		Assert.That(SpellbookLocalization._GetEtoSymbol("About %1"), Is.EqualTo("spellbook:eto.about_1"));
		Assert.That(SpellbookLocalization._GetEtoSymbol("..."), Is.Null);
		Assert.That(SpellbookLocalization._GetEtoSymbol(" "), Is.Null);
		Assert.That(SpellbookLocalization._GetEtoSymbol(null), Is.Null);
	}


	/// <summary>Enabling connects the texts of the Spellbook dialogs to the current locale.</summary>
	[Test]
	public void LocalizesSpellbookTexts()
	{
		TestPlatform.Run(() =>
		{
			Assert.That(SpellbookLocalization.Enabled, Is.False);

			_Locales.Select("de");
			SpellbookLocalization.Enable();
			Assert.That(SpellbookLocalization.Enabled, Is.True);
			Assert.That(ThemedMessageBoxTexts.Yes, Is.EqualTo("&Ja"));
			Assert.That(ThemedMessageBoxTexts.Cancel, Is.EqualTo("Cancel"));

			SpellbookLocalization.Disable();
			Assert.That(SpellbookLocalization.Enabled, Is.False);
			Assert.That(ThemedMessageBoxTexts.Yes, Is.EqualTo("&Yes"));
		});
	}


	/// <summary>The default direction of the application follows the reading direction of the current locale.</summary>
	[Test]
	public void AppliesReadingDirection()
	{
		TestPlatform.Run(() =>
		{
			_Locales.Select("en");
			SpellbookLocalization.Enable();
			Assert.That(TextDirection.Default, Is.EqualTo(TextFlow.LEFT_TO_RIGHT));

			_Locales.Select("ar");
			Assert.That(TextDirection.Default, Is.EqualTo(TextFlow.RIGHT_TO_LEFT));

			_Locales.Select("de");
			Assert.That(TextDirection.Default, Is.EqualTo(TextFlow.LEFT_TO_RIGHT));
		});
	}
}
