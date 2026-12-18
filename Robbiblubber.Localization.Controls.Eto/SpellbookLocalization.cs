namespace Robbiblubber.Localization.Controls;

using System.Text;

using Eto.Forms;

using Robbiblubber.Spellbook.Controls;



/// <summary>This class localizes the dialogs of the Spellbook Controls Library and the built-in texts of Eto.Forms, and applies the
///          reading direction of the current locale to the application.</summary>
/// <remarks><para>The Spellbook Controls Library does not depend on the Localization Library. Its dialogs,
///          <see cref="ThemedMessageBox"/> and the exception dialog of <see cref="ExceptionHandler"/>, ask
///          <see cref="ControlTexts.LookUp"/> for their texts. <see cref="Enable"/> connects this function to
///          <see cref="Locale.LookUp(string?, string?)"/>, so the dialogs show the texts of the current locale each time they are
///          opened.</para>
///          <para><see cref="Enable"/> also handles <see cref="Application.LocalizeString"/>, so the texts Eto.Forms supplies
///          itself, such as the buttons of message boxes, the default menus and the key names of shortcuts, are localized. Their
///          symbols are <c>spellbook:eto.</c> and the text in lower case without mnemonics and punctuation, for example
///          <c>spellbook:eto.yes</c> for <c>&amp;Yes</c>. Eto.Forms asks for these texts when it creates a control, so controls that
///          exist keep their texts when the locale changes. The application is created before <see cref="Enable"/> is called.</para>
///          <para>With <see cref="ApplyRightToLeft"/> set, the default direction of the application (<see cref="TextDirection.Default"/>)
///          is right to left while the current locale reads from right to left (<see cref="Locale.RightToLeft"/>); open windows
///          follow when the locale changes.</para>
///          <para>The language tables have the prefix <c>spellbook</c>, one table per dialog and locale
///          (<c>spellbook.msgbox.de.ltab</c>, <c>spellbook.exception.de.ltab</c>, <c>spellbook.eto.de.ltab</c>) for <c>de</c>,
///          <c>en</c>, <c>fr</c> and <c>id</c>. They are copied to the directory <c>locale</c> in the application directory, where
///          the default source of <see cref="Locale.Sources"/> finds them; an application that sets its own sources includes this
///          directory. Other locales are added with tables with the same prefix; a single text can be changed in a table of a later
///          source.</para>
///          <para>Texts that are set explicitly in <see cref="ThemedMessageBoxTexts"/> or <see cref="ExceptionHandlerTexts"/> are
///          used instead of the localization.</para></remarks>
public static class SpellbookLocalization
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static members                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Application whose texts are localized, NULL if none.</summary>
	private static Application? _Application = null;

	/// <summary>Determines if the reading direction of the locale is applied.</summary>
	private static bool _ApplyRightToLeft = true;

	/// <summary>Default direction before the localization set it to right to left, NULL if it has not set the direction.</summary>
	private static TextFlow? _PreviousDirection = null;



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Looks up a text.</summary>
	/// <param name="symbol">Symbol.</param>
	/// <param name="defaultText">Default text.</param>
	/// <returns>Returns the text of the current locale.</returns>
	private static string _LookUp(string symbol, string defaultText)
	{
		return Locale.LookUp(symbol, defaultText);
	}


	/// <summary>Connects the application, if it exists and is not connected.</summary>
	private static void _Connect()
	{
		if((_Application is not null) || (Application.Instance is not Application application)) { return; }

		_Application = application;
		_Application.LocalizeString += _Application_LocalizeString;
	}


	/// <summary>Applies the reading direction of the current locale to the application.</summary>
	private static void _ApplyDirection()
	{
		if(_ApplyRightToLeft && (Locale.Current?.RightToLeft ?? false))
		{
			if(TextDirection.Default == TextFlow.RIGHT_TO_LEFT) { return; }

			_PreviousDirection ??= TextDirection.Default;
			TextDirection.Default = TextFlow.RIGHT_TO_LEFT;
		}
		else { _ResetDirection(); }
	}


	/// <summary>Restores the default direction the application had before the localization set it.</summary>
	private static void _ResetDirection()
	{
		if(_PreviousDirection is not TextFlow previous) { return; }

		_PreviousDirection = null;
		TextDirection.Default = previous;
	}


	/// <summary>Updates the application after the locale has changed.</summary>
	private static void _Update()
	{
		if(!Enabled) { return; }

		_Connect();
		_ApplyDirection();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// internal static methods                                                                                          //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets the symbol for a built-in text of Eto.Forms.</summary>
	/// <param name="text">Text.</param>
	/// <returns>Returns the symbol, NULL if the text has no letters or digits.</returns>
	internal static string? _GetEtoSymbol(string? text)
	{
		if(string.IsNullOrWhiteSpace(text)) { return null; }

		StringBuilder rval = new();
		bool separate = false;
		foreach(char i in text)
		{
			if(i == '&') { continue; }

			if(char.IsLetterOrDigit(i))
			{
				if(separate && (rval.Length > 0)) { rval.Append('_'); }
				rval.Append(char.ToLowerInvariant(i));
				separate = false;
			}
			else { separate = true; }
		}

		return ((rval.Length == 0) ? null : ("spellbook:eto." + rval.ToString()));
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static properties                                                                                         //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Gets if the dialogs of the Spellbook Controls Library are localized.</summary>
	public static bool Enabled
	{
		get { return (ControlTexts.LookUp == _LookUp); }
	}


	/// <summary>Gets or sets if the reading direction of the current locale is applied to the application while the localization
	///          is enabled.</summary>
	/// <remarks>If set, <see cref="TextDirection.Default"/> is right to left while the current locale reads from right to left;
	///          when the locale changes to a left-to-right locale, the previous default direction is restored. The default is
	///          TRUE.</remarks>
	public static bool ApplyRightToLeft
	{
		get { return _ApplyRightToLeft; }
		set
		{
			if(value == _ApplyRightToLeft) { return; }

			_ApplyRightToLeft = value;
			if(Enabled) { _ApplyDirection(); }
		}
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// public static methods                                                                                            //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Localizes the dialogs of the Spellbook Controls Library and the built-in texts of Eto.Forms, and applies the
	///          reading direction of the current locale.</summary>
	/// <remarks>Call this method from the user interface thread after the application has been created.</remarks>
	public static void Enable()
	{
		if(!Enabled)
		{
			ControlTexts.LookUp = _LookUp;
			Locale.LocaleChanged += _Locale_LocaleChanged;
		}

		_Connect();
		_ApplyDirection();
	}


	/// <summary>Ends the localization; the dialogs show their English default texts or the texts set explicitly, and the
	///          default direction the application had before is restored.</summary>
	public static void Disable()
	{
		if(!Enabled) { return; }

		ControlTexts.LookUp = null;
		Locale.LocaleChanged -= _Locale_LocaleChanged;

		if(_Application is not null)
		{
			_Application.LocalizeString -= _Application_LocalizeString;
			_Application = null;
		}
		_ResetDirection();
	}



	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// event handlers                                                                                                   //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Handles the LocaleChanged event of <see cref="Locale"/>.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	/// <remarks>The event may be raised on any thread; the update is marshaled to the user interface thread.</remarks>
	private static void _Locale_LocaleChanged(object? sender, EventArgs e)
	{
		if(Application.Instance is not Application application) { return; }

		if(application.IsUIThread)
		{
			_Update();
		}
		else { application.AsyncInvoke(_Update); }
	}


	/// <summary>Handles the LocalizeString event of the application.</summary>
	/// <param name="sender">Sending object.</param>
	/// <param name="e">Event arguments.</param>
	private static void _Application_LocalizeString(object? sender, LocalizeEventArgs e)
	{
		if(e.LocalizedText is not null) { return; }

		string? symbol = _GetEtoSymbol(e.Text);
		if(symbol is null) { return; }

		if(Locale.TryLookUp(symbol, out string? text) && (text is not null)) { e.LocalizedText = text; }
	}
}
