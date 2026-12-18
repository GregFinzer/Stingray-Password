# Architecture

- **Desktop** hosts the Avalonia lifetime, windows and CommunityToolkit.Mvvm commands.
  MainViewModel reads SettingsViewModel, validates options and runs generation on a worker.
  MainWindow owns clipboard access and preference persistence.
- **Core** validates options, plans feasible combinations, generates passwords and checks candidates.
- **Data** supplies embedded dictionaries and JSON settings storage.
- **Tests** covers these layers with xUnit and Avalonia Headless.

## Error reporting

Diagnostics records application-defined events in bounded in-memory queues (100 activities and 200 log events)
and writes them through Serilog. Daily files under the local application data directory in
`StingrayPassword/Logs` retain up to five files. Reports omit arbitrary exception messages and data values.
Capture an incident on the failing thread before dispatching to the UI. ErrorReport adds window and environment
information once. ErrorDialog uses the same snapshot for preview, clipboard and Markdown export.

Only known operation failures should allow continued use. Unknown dispatcher failures propagate after logging.
A startup resource failure uses a fallback window and exits when the report closes.
Graphics details depend on the features exposed by the compositor. Never read UI control contents into event names.
