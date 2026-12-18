# Localization Controls Library for Eto.Forms

Localizes cross-platform Eto.Forms user interfaces with the locales and
language tables of the Localization Library on .NET 10. No platform-dependent
code.

[![NuGet](https://img.shields.io/nuget/v/Robbiblubber.Localization.Controls.Eto)](https://www.nuget.org/packages/Robbiblubber.Localization.Controls.Eto)
[![Downloads](https://img.shields.io/nuget/dt/Robbiblubber.Localization.Controls.Eto)](https://www.nuget.org/packages/Robbiblubber.Localization.Controls.Eto)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](https://github.com/robbiblubber/Robbiblubber.Localization.NET/blob/master/Robbiblubber.Localization.Controls.Eto/license.txt)

[Website](https://robbiblubber.org/en/projects/localization/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Localization.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Localization.NET/issues)


## Quick start

```
dotnet add package Robbiblubber.Localization.Controls.Eto
dotnet add package Robbiblubber.Spellbook.Controls.Eto.Wpf
```

Use `.Gtk` or `.Mac` instead of `.Wpf` for the Eto platform of your system.

```csharp
using Robbiblubber.Localization;
using Robbiblubber.Localization.Controls.Eto;

SpellbookLocalization.Enable();      // after the Application has been created

LocaleProvider provider = new(this);
provider.SetLocaleSymbol(_ButtonSend, "sample:button.send");
```

**Contents:** [Locale provider](#locale-provider) · [Locale selector](#locale-selector) ·
[Items and extensions](#items-and-extensions) ·
[Spellbook dialogs, Eto texts and reading direction](#spellbook-dialogs-eto-texts-and-reading-direction) ·
[Related packages](#related-packages)


## Overview

The robbiblubber.org Localization Controls Library for Eto.Forms localizes
cross-platform Eto.Forms user interfaces with the locales and language tables
of the robbiblubber.org Localization Library. It is the Eto.Forms counterpart
of the Windows Forms Localization Controls Library and builds on the Spellbook
Controls Library for Eto.Forms.

The application references the Spellbook platform package for its Eto platform
(`Robbiblubber.Spellbook.Controls.Eto.Wpf`, `.Gtk` or `.Mac`).


## Locale provider

**`LocaleProvider`** attaches locale symbols to the controls and other objects
of a window or panel. Eto.Forms has no designer extender properties, so the
symbols are set in code:

```csharp
LocaleProvider provider = new(this);
provider.SetLocaleSymbol(this, "sample:title");
provider.SetLocaleSymbol(_ButtonSend, "sample:button.send");
provider.SetToolTipLocaleSymbol(_ButtonSend, "sample:button.send.tip");
provider.SetAccessibleNameLocaleSymbol(_TextName, "sample:text.name.name");
```

- `SetLocaleSymbol` localizes the text of controls with a `Text` property,
  `Window.Title`, menu items, tool items, `GridColumn.HeaderText` and
  `Command.MenuText`/`ToolBarText`. Panes of a Spellbook `DockPanel` follow the
  title of their form. Other types are added with `RegisterText<T>(get, set)`.
- `SetToolTipLocaleSymbol` localizes tool tips; it replaces the Windows Forms
  component `LocalizableToolTip`.
- `SetAccessibleNameLocaleSymbol` and `SetAccessibleDescriptionLocaleSymbol`
  localize the accessible name and description of the Spellbook
  `Accessibility` API.

The text an object has when it is localized for the first time is its default
text. The provider localizes when the window or panel is loaded and, with
`AutoUpdate`, whenever the current locale changes; it raises `Localized`
afterwards, so texts composed in code can be updated there. With
`LocalizeItems`, it also localizes the localizable items of the controls in the
window. A provider bound to a window is disposed when the window is closed.

With `ApplyRightToLeft` (the default), the window or panel is laid out from
right to left (`TextDirection`) while the current locale reads from right to
left, and returns to the inherited direction when the locale changes to a
left-to-right locale. Unlike the Windows Forms component, the provider applies
the direction by default.


## Locale selector

**`LocaleSelector`** lets the user select a locale and applies it as current
locale (`AutoApply`). `DisplayStyle` (the `Style` property in Windows Forms)
chooses a themed drop-down list (`DROPDOWN`) or a button with the icon of the
locale that opens a menu: without arrow (`BUTTON`), with a drop-down arrow
(`ARROW_BUTTON`) or with a box with a drop-down arrow (`DROPDOWN_BUTTON`). Its
colors follow the theme of the application or of its window, with optional
overrides of single colors (`Colors`). The menu of the button styles is a menu
of the platform; Eto.Forms menu items cannot show an image and a check mark
together, so the selected locale is marked with a dot.


## Items and extensions

- **`LocalizableItem`** is a localizable item for themed combo boxes and for
  Eto.Forms list boxes, drop-downs and combo boxes; **`LocalizableTreeNode`**
  is a localizable node for themed tree views. The provider localizes them
  (`LocalizeItems`), or the `Localize()` extension methods for themed combo
  boxes, themed tree views, list controls and grid views. The items and the
  selection of a control are kept. Windows Forms list view items and column
  headers have no counterpart; grid columns are localized by the provider.
- **`CreateSmallImage()`** and **`CreateLargeImage()`** create bitmaps from the
  icons of a locale, **`CreateImage(size)`** a bitmap of a given size.
  **`CreateIcon(size)`** creates an icon with a frame for each display scale,
  so icons of 16 × 16 and 32 × 32 pixels look sharp at any display scaling.


## Spellbook dialogs, Eto texts and reading direction

The dialogs of the Spellbook Controls Library (`ThemedMessageBox` and the
exception dialog of `ExceptionHandler`) do not depend on this library; they ask
`ControlTexts.LookUp` for their texts. **`SpellbookLocalization.Enable()`**
connects them to the current locale, usually once at the start of the
application, after the `Application` has been created. `Disable()` ends the
localization.

`Enable()` also localizes the texts Eto.Forms supplies itself, such as the
buttons of message boxes, the default menus and the names of modifier keys,
through `Application.LocalizeString`. Their symbols are `spellbook:eto.` and
the text in lower case without mnemonics and punctuation, for example
`spellbook:eto.yes` for `&Yes`.

With `SpellbookLocalization.ApplyRightToLeft` (the default), the default
direction of the application (`TextDirection.Default`) is right to left while
the current locale reads from right to left. Open windows, message boxes and
dialogs follow when the locale changes, also back to left to right.

The language tables have the prefix `spellbook` (`spellbook.msgbox.de.ltab`,
`spellbook.exception.de.ltab`, `spellbook.eto.de.ltab`,
`spellbook.editcommands.de.ltab` for the texts of `EditCommandProvider`) for
`de`, `en`, `fr` and `id`. The build copies them to `locale` in the application
directory, where the default source finds them; an application that sets its
own `Locale.Sources` includes this directory. Other locales are added with
tables with the prefix `spellbook`. Texts set explicitly in
`ThemedMessageBoxTexts` or `ExceptionHandlerTexts` win over the localization.


## Related packages

| Package                                                                                                      | Purpose                                         |
|--------------------------------------------------------------------------------------------------------------|-------------------------------------------------|
| [`Robbiblubber.Localization`](https://www.nuget.org/packages/Robbiblubber.Localization)                      | Locale definitions and language tables          |
| [`Robbiblubber.Localization.Controls`](https://www.nuget.org/packages/Robbiblubber.Localization.Controls)   | Localization of Windows Forms user interfaces   |
| [`Robbiblubber.Localization.Controls.Eto`](https://www.nuget.org/packages/Robbiblubber.Localization.Controls.Eto) | Localization of Eto.Forms user interfaces (this package) |
| [`Robbiblubber.Spellbook.Controls.Eto`](https://www.nuget.org/packages/Robbiblubber.Spellbook.Controls.Eto) | Eto.Forms controls                              |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Localization.NET/blob/master/Robbiblubber.Localization.Controls.Eto/license.txt)
