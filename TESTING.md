# Testing

Use the .NET 10 SDK at the repository root. Run `dotnet test Stingray.Password.slnx -c Release`
for the full suite, including headless integration tests. Filter with
`dotnet test --filter FullyQualifiedName~ErrorReportTests` for diagnostics.

Use xUnit facts for Core and Data behavior. For window and clipboard tests use AvaloniaFact,
open a MainWindow with a null settings path and close it in a finally block.
Use temporary directories for preference I/O and synthetic inputs throughout.

For a platform smoke test, launch a disposable profile with malformed settings.json.
Review the diagnostic preview, copy it and compare with a saved Markdown file.
Check the log actions, theme, display scaling and the blank GitHub form without submitting.
Confirm that no local user paths or test secrets appear in the report.
