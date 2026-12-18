# Localization Editor

Windows Forms application (`led`) for editing language tables and locale
definitions on .NET 10 (Windows).

[Website](https://robbiblubber.org/en/projects/localization/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Localization.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Localization.NET/issues)


## Quick start

```
dotnet run --project Robbiblubber.Localization.Editor
```

Open an existing table or create one with **File › New › Table**. Press **F1**
for context help.

**Contents:** [Usage](#usage) · [AI Support](#ai-support) ·
[Generating tables and regional patches](#generating-tables-and-regional-patches) ·
[Translating an HTML help folder](#translating-an-html-help-folder) ·
[Building and distributing](#building-and-distributing) · [Related projects](#related-projects)


## Overview

The Localization Editor (`led`) edits language tables (`.ltab`, `.cltab`) and
locale definitions (`.locale`). It supports search and replace, a text editor
for multiline entries, sorting and importing missing entries from another
table. The user interface and offline help are available in English, German,
French and Indonesian.


## Usage

Open an existing table or create one with **File › New › Table**. Set a locale
key such as `en` and the prefixes used by your application. Add a symbol and
its text for each row, then save the table. Both the text and compressed
language table formats can be edited in the same window.

Press **F1** for context help. Start pages are available in
[English](help/en/index.html), [Deutsch](help/de/index.html),
[Français](help/fr/index.html) and [Bahasa Indonesia](help/id/index.html).


## AI Support

Under **Tools › Settings… › AI Support**, enable AI integration and open
**Configure…**. Select local or remote Ollama, an OpenAI-compatible API
(including Azure OpenAI), or GitHub Copilot. The model dialog offers
**Test Model**. Changes are applied with **OK** in Settings.

Choose an editor-specific or shared per-user model configuration. Either
file can be password-protected. Saving a new local Ollama configuration
prepares the selected model, including starting or installing Ollama and
downloading the model when needed. The
[AI Support help](help/en/settings.html#ai) covers the provider fields,
settings scope, password protection and which data is sent to the provider.


## Generating tables and regional patches

Open a source table containing at least one symbol and choose **Tools › Generate…** or press **Ctrl+G**.
Select a language or enter a code such as `de-AT`. The result opens as a
new, unsaved table for review. For a regional variant of the source locale,
such as `de-CH` from `de`, the editor can generate a patch containing just
the adapted entries. The target locale definition's base key controls which
texts the application uses for missing entries.

See [Generate a language table](help/en/tools.html#generate) for the full
workflow and Ollama's handling of individual entries that cannot be translated.

The language picker displays names in the editor’s interface language. Its
display names come from Unicode CLDR 48 via ICU and are shipped as separate
`led.languages.<language>.ltab` tables. See the [Unicode license notice](../res/led.languages.license.txt).


## Translating an HTML help folder

Choose **Tools › Translate Help...** (**Ctrl+T**) from any document window.
Select the source folder for one language, a separate destination folder and
the target language. For example, translate `help/en` into `help/de` with
target language `de`. The two folders must be separate directory trees.

Click **Translate** to process HTML pages and copy accompanying files,
including subfolders. The status bar shows the current filename and progress
through all files. If the destination already contains entries, the editor
asks before the run whether matching files may be replaced. On success the
dialog stays open and displays **Done.** Open the translated start page in a
browser to review the result. See the [help translation guide](help/en/tools.html#translate-help).


## Building and distributing

Keep the output's `help` and `locale` directories beside `led.exe`. The
project copies the shipped editor tables from `res/led.<language>.ltab`. The
corresponding hyphenated files under `res` are available for embedding with
MSBuild.

The editor uses [Localization Generation](../Robbiblubber.Localization.Generation/readme.md)
for language tables and regional patches. For HTML help, the editor uses
HtmlAgilityPack and the selected provider’s chat client. Keep the Copilot
runtime files with the application for distributions that support GitHub
Copilot.


## Related projects

| Project                                                                           | Purpose                                      |
|-----------------------------------------------------------------------------------|----------------------------------------------|
| [`Robbiblubber.Localization`](../Robbiblubber.Localization)                       | Locale definitions and language tables       |
| [`Robbiblubber.Localization.Generation`](../Robbiblubber.Localization.Generation) | Translates language tables with a language model |
| [`Robbiblubber.Localization.Builder`](../Robbiblubber.Localization.Builder)       | Command line tool for locale definitions     |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Localization.NET/blob/master/Robbiblubber.Localization/license.txt)
