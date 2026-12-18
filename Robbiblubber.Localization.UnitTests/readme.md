# Localization Tests

NUnit tests for the Localization Library, the Windows Forms controls, the
editor and the locale definition build tool on .NET 10 (Windows).

[Website](https://robbiblubber.org/en/projects/localization/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Localization.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Localization.NET/issues)


## Quick start

Run the suite from the repository root:

```sh
dotnet test Robbiblubber.Localization.UnitTests/Robbiblubber.Localization.UnitTests.csproj
```

**Contents:** [Overview](#overview) · [Related projects](#related-projects)


## Overview

The embedded files in `TestData` are fixtures for the localization sources
and table readers. The editor's shipped resources are under `res` at the
repository root.


## Related projects

| Project                                                                                   | Purpose                                      |
|-------------------------------------------------------------------------------------------|----------------------------------------------|
| [`Robbiblubber.Localization`](../Robbiblubber.Localization)                               | Locale definitions and language tables       |
| [`Robbiblubber.Localization.Controls`](../Robbiblubber.Localization.Controls)             | Localization of Windows Forms user interfaces |
| [`Robbiblubber.Localization.Controls.Eto.UnitTests`](../Robbiblubber.Localization.Controls.Eto.UnitTests) | Tests for the Eto.Forms controls |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Localization.NET/blob/master/Robbiblubber.Localization/license.txt)
