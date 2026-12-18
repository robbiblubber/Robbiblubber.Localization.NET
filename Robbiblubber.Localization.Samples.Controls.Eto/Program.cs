namespace Robbiblubber.Localization.Samples.Controls;

using Eto;
using Eto.Forms;

using Robbiblubber.Localization.Controls;
using Robbiblubber.Spellbook.Controls;

using System.IO;



/// <summary>This class provides the application entry point.</summary>
internal static class Program
{
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
	// private static methods                                                                                           //
	//////////////////////////////////////////////////////////////////////////////////////////////////////////////////////

	/// <summary>Runs the application.</summary>
	/// <param name="args">Command line arguments: <c>--locale</c> followed by a locale key (<c>en</c>, <c>de</c>, <c>fr</c> or
	///                    <c>ar</c>) selects the initial locale; <c>--theme</c> followed by a theme identifier (<c>light</c>,
	///                    <c>dark</c>, <c>auto</c> or <c>system</c>) selects the initial theme.</param>
	/// <remarks>The locales and language tables are loaded from the <c>locale</c> directory next to the application.</remarks>
	[STAThread]
	private static void Main(string[] args)
	{
		Application app = new(Platform.Detect);

		ExceptionHandler.Caption = "Localization Controls Sample";
		ExceptionHandler.Install();

		Locale.Sources.Set(new DirectoryLocalizationSource(Path.Combine(AppContext.BaseDirectory, "locale")));
		SpellbookLocalization.Enable();

		int index = Array.IndexOf(args, "--locale");
		if((index >= 0) && (index < (args.Length - 1)))
		{
			Locale.Current = Locale.Locales.FirstOrDefault(m => m.Key == args[index + 1]) ?? Locale.Current;
		}

		index = Array.IndexOf(args, "--theme");
		app.Run(new MainWindow(((index >= 0) && (index < (args.Length - 1))) ? args[index + 1] : null));
	}
}
