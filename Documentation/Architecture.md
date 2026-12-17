# Architecture

Stingray Password is a local .NET 10 desktop app. Each arrow below points
from a caller to a dependency.

```mermaid
flowchart TD
    subgraph Desktop["Stingray.Password.Desktop"]
        App["Program and App"] --> Window["MainWindow"]
        Window --> VM["MainViewModel"]
        VM --> Settings["SettingsViewModel"]
        Window --> Storage["Preferences"]
    end
    subgraph Core["Stingray.Password.Core"]
        Policy["PasswordOptions"]
        Options["OptionsValidator"] --> Plan["GenerationPlan"]
        Generator["PasswordGenerator"] --> Plan
        Generator --> Letters["LetterGenerator"]
        Generator --> Placement
        Checker["PasswordValidator"] --> Placement
        Checker --> Options
        Generator --> Options
    end
    subgraph Data["Stingray.Password.Data"]
        Dictionary["EnglishDictionary"] --> Words["Popular.txt and English.gz"]
        File["SettingsFile"] --> JSON["settings.json"]
    end
    Settings --> Policy
    Storage --> Policy
    Window --> File
    VM --> Options
    VM --> Generator
    VM --> Checker
    Letters --> Dictionary
    Checker --> Dictionary
    Tests["Stingray.Password.Tests"] --> Desktop
    Tests --> Core
```

## Where to start

| Change | First files to inspect |
| --- | --- |
| Window layout or colors | [MainWindow.axaml](../Stingray.Password.Desktop/MainWindow.axaml) and [App.axaml](../Stingray.Password.Desktop/App.axaml) |
| Commands and screen state | [MainViewModel.cs](../Stingray.Password.Desktop/MainViewModel.cs) |
| Input parsing or defaults | [SettingsViewModel.cs](../Stingray.Password.Desktop/SettingsViewModel.cs) and [PasswordOptions.cs](../Stingray.Password.Core/PasswordOptions.cs) |
| Allowed combinations | [OptionsValidator.cs](../Stingray.Password.Core/OptionsValidator.cs) and [GenerationPlan.cs](../Stingray.Password.Core/GenerationPlan.cs) |
| Word construction | [LetterGenerator.cs](../Stingray.Password.Core/LetterGenerator.cs) and [EnglishDictionary.cs](../Stingray.Password.Data/EnglishDictionary.cs) |
| Character positions | [Placement.cs](../Stingray.Password.Core/Placement.cs) |
| Checking existing passwords | [PasswordValidator.cs](../Stingray.Password.Core/PasswordValidator.cs) |

## Window lifetime

1. [Program.cs](../Stingray.Password.Desktop/Program.cs) initializes
   Avalonia and checks that the embedded dictionaries load.
2. [MainWindow](../Stingray.Password.Desktop/MainWindow.axaml.cs) loads
   [Preferences](../Stingray.Password.Desktop/Preferences.cs) through
   [SettingsFile](../Stingray.Password.Data/SettingsFile.cs). The view model
   validates the saved options before binding them. Missing files use defaults.
   Invalid files also show a status message.
3. CommunityToolkit.Mvvm generates observable properties and commands.
   Changing `IsDarkMode` notifies `Theme`, which updates the window's
   `RequestedThemeVariant`. Each custom brush has a light and a dark entry.
4. On `Closed`, the view model supplies the current valid options or falls
   back to the last loaded, generated or reset configuration. The store writes
   a temporary JSON file in the same directory and replaces the prior file.
   Only generator options and the theme belong in this file. Keep passwords,
   checker input and clipboard contents out of settings and logs.

To add a generator option, update the policy, its screen mapping in both
directions, validation, generation and the checker. Add round-trip tests in
[PreferencesTests](../Stingray.Password.Tests/PreferencesTests.cs) and
cover the rule in the [generation and validation tests](../Stingray.Password.Tests).
