# Localization Controls Sample

Windows Forms sample for the Localization Controls Library on .NET 10
(Windows): updates a running application when the current language changes.

[Website](https://robbiblubber.org/en/projects/localization/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Localization.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Localization.NET/issues)


## Quick start

```sh
dotnet run --project Robbiblubber.Localization.Samples.Controls.csproj --framework net10.0-windows
```

**Contents:** [Overview](#overview) · [Related projects](#related-projects)


## Overview

The sample shows how the
[Localization Controls Library](../Robbiblubber.Localization.Controls/readme.md)
updates a running application when the current language changes.

Select English, German, French or Arabic with one of the four locale selector
styles. Try Arabic with right-to-left layout enabled. The log shows locale
metadata and events raised during localization. See `MainWindow.cs` and
`MainWindow.Designer.cs` for the event handlers and symbol bindings.

The `locale` directory contains the sample's locale definitions and
language tables. The project copies them next to the executable.


## Related projects

| Project                                                                                   | Purpose                                      |
|-------------------------------------------------------------------------------------------|----------------------------------------------|
| [`Robbiblubber.Localization.Controls`](../Robbiblubber.Localization.Controls)             | Localization of Windows Forms user interfaces |
| [`Robbiblubber.Localization.Samples.Controls.Eto`](../Robbiblubber.Localization.Samples.Controls.Eto) | The same sample for Eto.Forms    |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Localization.NET/blob/master/Robbiblubber.Localization/license.txt)
