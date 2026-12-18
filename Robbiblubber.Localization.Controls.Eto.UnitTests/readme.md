# Localization Controls Tests for Eto.Forms

NUnit tests for the Localization Controls Library for Eto.Forms on .NET 10.

[Website](https://robbiblubber.org/en/projects/localization/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Localization.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Localization.NET/issues)


## Quick start

Run the suite from the repository root:

```sh
dotnet test Robbiblubber.Localization.Controls.Eto.UnitTests/Robbiblubber.Localization.Controls.Eto.UnitTests.csproj
```

**Contents:** [Overview](#overview) · [Related projects](#related-projects)


## Overview

The project covers the locale provider, localizable items and the localization
of the Spellbook dialogs. It uses the Eto platform of the operating system:
WPF on Windows and GTK elsewhere. On Linux without a desktop, run it with a
virtual display such as Xvfb.

The tests write their locales and language tables to a temporary directory.


## Related projects

| Project                                                                                   | Purpose                                      |
|-------------------------------------------------------------------------------------------|----------------------------------------------|
| [`Robbiblubber.Localization.Controls.Eto`](../Robbiblubber.Localization.Controls.Eto)     | Localization of Eto.Forms user interfaces    |
| [`Robbiblubber.Localization.UnitTests`](../Robbiblubber.Localization.UnitTests)           | Tests of the other libraries and tools       |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Localization.NET/blob/master/Robbiblubber.Localization/license.txt)
