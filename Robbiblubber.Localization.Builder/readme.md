# robbiblubber.org Locale Definition Build Tool

The Locale Definition Build Tool (`bloc`) creates and inspects `.locale`
files from the command line. A locale definition sets the locale key, display
name, base locale, reading direction and icons. The tool targets .NET 8 and
.NET 10.

## Usage

```sh
bloc de.locale -k de -n Deutsch -s de16.png -l de32.png
bloc de-AT.locale -t de.locale -k de-AT -n "Deutsch (Österreich)" -b de
bloc -p de-AT.locale
```

The first command creates a locale definition with small and large icons.
The second uses it as a template, sets a new key and name, and configures
`de` as the base locale for missing texts. The third displays the saved
definition. Use `bloc -i` for interactive entry or `bloc --help` for all
options. An existing output file requires `--overwrite`.

Use the [Localization Editor](../Robbiblubber.Localization.Editor/readme.md)
to create or update the matching language tables. The
[locale definition help](../Robbiblubber.Localization.Editor/help/en/definitions.html)
explains the fields and icon sizes.

The software is provided under the [MIT license](../Robbiblubber.Localization/license.txt).
