# robbiblubber.org Localization for .NET

This repository contains the localization libraries, the Windows Localization
Editor and the command-line tool for building locale definitions. Language
tables hold the texts of one language. Locale definitions describe a language,
its icons, its reading direction and the base locale for missing texts.

## Libraries and tools

| Project | Purpose |
| --- | --- |
| [Localization Library](Robbiblubber.Localization/readme.md) | Loads locale definitions and language tables and looks up localized texts. |
| [Localization Controls](Robbiblubber.Localization.Controls/readme.md) | Localizes Windows Forms controls and provides a locale selector. |
| [Localization Controls for Eto.Forms](Robbiblubber.Localization.Controls.Eto/readme.md) | Localizes cross-platform Eto.Forms user interfaces with the Spellbook controls, including right-to-left layout, and provides a locale selector. |
| [Localization Editor](Robbiblubber.Localization.Editor/readme.md) | Edits tables and definitions, imports missing entries, and can generate translations and regional patches with a language model. |
| [Localization Generation](Robbiblubber.Localization.Generation/readme.md) | Provides the language table generator for applications using the shared model configuration. |
| [Locale Definition Build Tool](Robbiblubber.Localization.Builder/readme.md) | Creates and inspects locale definitions from the command line. |
| [Windows Forms sample](Robbiblubber.Localization.Samples.Controls/readme.md) | Shows live localization, locale selectors and right-to-left layouts. |
| [Eto.Forms sample](Robbiblubber.Localization.Samples.Controls.Eto/readme.md) | Shows the same on Windows (WPF) and Linux (GTK). |

## Building from source

The library and tool projects target .NET 10. Run the editor and
the Windows Forms projects on Windows; the Eto.Forms projects also run on Linux. The project references expect
`Robbiblubber.Spellbook.NET` and `Robbiblubber.Util.NET` beside this
repository. Use a .NET 10 SDK to build the solution.

```sh
dotnet build Robbiblubber.Localization.NET.sln
```

The [NUnit test project](Robbiblubber.Localization.UnitTests/readme.md) targets
.NET 10 on Windows.

For general information see [robbiblubber.org](https://robbiblubber.org/).
The software is provided under the [MIT license](Robbiblubber.Localization/license.txt).
