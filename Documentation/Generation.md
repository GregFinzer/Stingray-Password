# From Generate passwords to a password

Start in [MainWindow.axaml](../Stingray.Password.Desktop/MainWindow.axaml)
and search for `GenerateCommand`. CommunityToolkit.Mvvm generates that
command from the `[RelayCommand]` attribute on `GenerateAsync`. There is
no separate button click handler.

```mermaid
flowchart TD
    Button["Generate passwords button"] --> Command["MainViewModel.GenerateCommand"]
    Command --> Generate["MainViewModel.GenerateAsync"]
    Generate --> Read["SettingsViewModel.Read"]
    Read --> Validate["OptionsValidator.Validate"]
    Validate -->|Invalid| Error["Clear output and show Status"]
    Validate -->|Valid| Task["Task.Run → GenerateText"]
    Task --> Batch["PasswordGenerator.Generate"]
    Batch --> Guard["Validate options and find feasible plans"]
    Guard --> One["GenerateOne for each requested password"]
    One --> Counts["Limits.Intersect and Pick"]
    Counts --> Letters["LetterGenerator.Create"]
    Letters --> Popular["Popular → EnglishDictionary.OfLength"]
    Letters --> Sound["Nonsense → BuildSyllables → EnglishDictionary.Contains"]
    Letters --> Mixed["MixedLetters → random letters and shuffle"]
    Popular --> Insert["Placement.Insert for numbers, then specials"]
    Sound --> Insert
    Mixed --> Insert
    Insert --> Password["Placement.ToString"]
    Password --> Result["GenerateText joins completed batch"]
    Result --> View["Output and Summary update the window"]
```

## Trace one example

Choose **Popular Words** and set both length fields to 13, both word fields
to 2, both number fields to 2, both special fields to 1 and the allowed
symbols to `!`. Place numbers on the left and specials on the right.
Leave the other defaults in place and request one password.

1. [SettingsViewModel.Read](../Stingray.Password.Desktop/SettingsViewModel.cs)
   parses numeric text into a `PasswordOptions` record. Invalid numeric text
   maps to a negative value that validation rejects.
2. [OptionsValidator](../Stingray.Password.Core/OptionsValidator.cs) checks
   ranges and asks [GenerationPlan.Find](../Stingray.Password.Core/GenerationPlan.cs)
   whether any combination fits. Here ten letters remain for two words.
3. [MainViewModel](../Stingray.Password.Desktop/MainViewModel.cs) disables
   editing during the batch and starts the work on a background thread.
   [PasswordGenerator.Generate](../Stingray.Password.Core/PasswordGenerator.cs)
   validates again so direct callers receive the same checks.
4. Put a breakpoint in `GenerateOne` at `LetterGenerator.Create`. Inspect
   `letters`, `numbers`, `specials` and `plan.Words`. Expect 10, 2, 1 and 2.
   [LetterGenerator](../Stingray.Password.Core/LetterGenerator.cs) chooses
   lengths that leave enough letters for the remaining words. A possible
   split is five plus five.
5. [Placement](../Stingray.Password.Core/Placement.cs) inserts the digits
   and symbol. An illustrative result is `12AppleTiger!`. Assert the counts
   and placement in tests because each run can select different values.
6. Back on the UI thread, the command updates the bound output and count.
   **Check** takes a separate path through `MainViewModel.Check` and
   [PasswordValidator.Validate](../Stingray.Password.Core/PasswordValidator.cs).
   It reuses the placement rules and never generates a new password.
