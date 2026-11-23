# robbiblubber.org Localization Controls Sample

This Windows Forms sample shows how the
[Localization Controls Library](../Robbiblubber.Localization.Controls/readme.md)
updates a running application when the current language changes. The sample
targets .NET 8 and .NET 10 on Windows.

## Running the sample

```sh
dotnet run --project Robbiblubber.Localization.Samples.Controls.csproj --framework net10.0-windows
```

Select English, German, French or Arabic with one of the four locale selector
styles. Try Arabic with right-to-left layout enabled. The log shows locale
metadata and events raised during localization. See `MainWindow.cs` and
`MainWindow.Designer.cs` for the event handlers and symbol bindings.

The `locale` directory contains the sample's locale definitions and
language tables. The project copies them next to the executable.

The software is provided under the [MIT license](../Robbiblubber.Localization/license.txt).
