# robbiblubber.org Localization Tests

This NUnit test project covers the Localization library, Windows Forms
controls, editor and locale definition build tool. It targets .NET 10 on
Windows.

Run the suite from the repository root:

```sh
dotnet test Robbiblubber.Localization.UnitTests/Robbiblubber.Localization.UnitTests.csproj
```

The embedded files in `TestData` are fixtures for the localization sources
and table readers. The editor's shipped resources are under `res` at the
repository root.
