# Localization Generation Library

Translates a language table or produces a regional patch with a configured
language model on .NET 10. No platform-dependent code.

[Website](https://robbiblubber.org/en/projects/localization/) ·
[Repository](https://github.com/robbiblubber/Robbiblubber.Localization.NET) ·
[Issues](https://github.com/robbiblubber/Robbiblubber.Localization.NET/issues)


## Quick start

Reference the project and pass a `ModelConfiguration` to `LocaleGenerator`:

```csharp
using Robbiblubber.Localization.Definition;
using Robbiblubber.Localization.Generation;
using Robbiblubber.Util.LanguageModels;

static async Task<LanguageTable> TranslateAsync(
	ModelConfiguration model, LanguageTable source, CancellationToken cancellationToken)
{
	LocaleGenerator generator = new(model);
	return await generator.Create(source, "de", cancellationToken);
}
```

**Contents:** [Overview](#overview) · [Usage](#usage) · [Response validation](#response-validation) ·
[Related projects](#related-projects)


## Overview

The robbiblubber.org Localization Generation Library uses a configured language
model to translate a `LanguageTable` or produce a regional patch. It uses
`Robbiblubber.Localization` for language tables and
`Robbiblubber.Util.LanguageModels` for model configuration. The generator
supports Ollama, OpenAI-compatible Chat Completions and GitHub Copilot.


## Usage

Pass an existing `ModelConfiguration` to `LocaleGenerator`. Use the host's
AI settings to select and prepare the model before generating a table.

- **`Create`** returns a complete table with the source symbols and metadata.
  The result has the requested locale key and can be saved by the caller.
- **`CanCreatePatch`** checks whether the target is a more specific variant
  of the source locale, such as `de-CH` for `de`.
- **`CreatePatch`** returns just the texts that change in that variant.
  An empty patch means the model returned no adaptations. Set the base key
  in the target locale definition so the application can look up missing
  texts in the base locale.
- **`CreateWithReport`** returns a table and an `Untranslated` list of
  symbols that Ollama could not translate or adapt after retrying. A complete
  table keeps the source text for those symbols. A patch inherits those texts
  through the base locale. Present the list when accepting partial results.

Each operation works in memory and accepts a cancellation token. The result
can be reviewed and saved independently of the source table. Symbols, source
texts and language codes are included in the requests to the configured model.


## Response validation

The generator checks the returned IDs, placeholders and markup. With Ollama
it processes entries in smaller batches and retries individual invalid or
missing translations. The standard `Create` and `CreatePatch` methods raise
an exception when an individual retry fails. A provider failure, cancellation
or a run with no usable entries after retries also prevents a partial result.


## Related projects

| Project                                                                     | Purpose                                      |
|-----------------------------------------------------------------------------|----------------------------------------------|
| [`Robbiblubber.Localization`](../Robbiblubber.Localization)                 | Locale definitions and language tables       |
| [`Robbiblubber.Localization.Editor`](../Robbiblubber.Localization.Editor)   | Editor that uses the generator               |
| [`Robbiblubber.Localization.Cli`](../Robbiblubber.Localization.Cli)         | Command line tool that uses the generator    |


## License

[MIT](https://github.com/robbiblubber/Robbiblubber.Localization.NET/blob/master/Robbiblubber.Localization/license.txt)
