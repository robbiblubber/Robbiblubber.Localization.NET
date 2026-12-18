# Localization Controls Sample for Eto.Forms

Eto.Forms sample for the Localization Controls Library for Eto.Forms on
.NET 10: updates a running application when the current language changes. It
runs with WPF on Windows and with GTK on Linux.

[Website](https://robbiblubber.org/en/projects/localization/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Localization.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Localization.NET/issues)


## Quick start

```sh
dotnet run --project Robbiblubber.Localization.Samples.Controls.Eto.csproj -- --locale de
```

**Contents:** [Overview](#overview) · [Related projects](#related-projects)


## Overview

The sample shows how the
[Localization Controls Library for Eto.Forms](../Robbiblubber.Localization.Controls.Eto/readme.md)
updates a running application when the current language changes. It is the
counterpart of the [Windows Forms sample](../Robbiblubber.Localization.Samples.Controls/readme.md)
and uses its locale definitions and language tables.

`--locale` followed by `en`, `de`, `fr` or `ar` selects the initial locale.
Select a locale with one of the four locale selector styles. Arabic reads from
right to left: the window, its menus and the message boxes are mirrored while
it is selected and return to left to right when another locale is selected.
The options on the right switch the provider and selector settings, change the
locale from a background thread and write the texts Eto.Forms localizes to the
log. See `MainWindow.cs` for the symbol bindings.


## Related projects

| Project                                                                                   | Purpose                                      |
|-------------------------------------------------------------------------------------------|----------------------------------------------|
| [`Robbiblubber.Localization.Controls.Eto`](../Robbiblubber.Localization.Controls.Eto)     | Localization of Eto.Forms user interfaces    |
| [`Robbiblubber.Localization.Samples.Controls`](../Robbiblubber.Localization.Samples.Controls) | The same sample for Windows Forms        |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Localization.NET/blob/master/Robbiblubber.Localization/license.txt)
