# ltab

Build Robbiblubber.Localization.Cli in the localization solution. Run the following commands with the build directory on PATH.

```text
ltab list [<DIR>]
ltab sync [--dry-run|-D] [--model|-M <FILE>] [--refresh|-R <KEYS>] [--targets|-T] <TARGETS> [<DIR>]
ltab gen  [--dry-run|-D] [--model|-M <FILE>] [--targets|-T] <TARGETS> [<DIR>]
```

## Examples

```powershell
ltab list
ltab list "C:\bla\test.*.ltab"
ltab sync -D de,fr,id
ltab sync -M "C:\config\led.models" -R tst.name,tst.descr -T de,fr "C:\bla\*.en.ltab"
ltab gen --dry-run --targets de,de-CH "C:\bla"
ltab gen de-CH "C:\bla\test.de.ltab"
```

## Selection

The default root is the current directory. Directories and filename patterns include all subdirectories, including build and sample folders. Directory links are skipped. Quote wildcard patterns so the shell passes them to ltab. An existing file selects just that file. The list command prints one absolute path per matching language table.

Each translation family shares a directory and filename prefix. For example, led.en.ltab and led.de.ltab belong together. The older led-en.ltab spelling forms a separate family. The header language must match the filename suffix. A family containing only requested targets is skipped.

For translation, ltab prefers English among the matched base languages outside the target list. A single other base language also works. If only regional variants of one matching base are requested, that base can be used directly. Use a pattern such as *.fr.ltab to resolve an ambiguous selection. Target files are siblings of the source and may fall outside the input pattern.

## Updates

- **sync** adds missing symbols and preserves existing translations and extra symbols. Use -R with a comma-separated list of exact symbols to retranslate selected values. Keys apply to each source that contains them. The command reports keys absent from the whole selection.
- **gen** regenerates each target from scratch, replacing manual translations and removing extra entries. An incomplete generation leaves the previous file in place. Successful destinations are saved independently.
- **-D** shows the planned action and entry count for each target without loading a model or writing files. For patches this counts entries to be reviewed. The model determines how many overrides are needed.

For a regional target such as de-CH, ltab uses a sibling de table if available. Request de,de-CH together to update the base first. Without a base, the generator translates directly into a full regional table. A patch stores only overrides. The header field inherited-hash identifies the set of missing symbols that have already been checked. A changed set or a missing fingerprint triggers another review of missing symbols. Refreshing a regional override can restore inheritance. Use -R for changed text under an existing key.

The default model uses shared AI settings. Select an application-specific file with -M. Set LTAB_MODEL_PASSWORD in the process environment for protected settings. The previous --to, --model-file and --refresh-key spellings remain available.

The exit code is 0 for success, 1 for invalid arguments and 2 for incomplete work or a translation search with no matching files.
