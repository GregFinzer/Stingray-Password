using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Stingray.Password.Core;
using Serilog.Events;

namespace Stingray.Password.Desktop;

internal sealed partial class MainViewModel(Func<string, Task> copy, Action<Incident> reportError) : ObservableObject
{
    private PasswordOptions _lastValid = new();

    internal void Restore(Preferences preferences, bool failed)
    {
        IsDarkMode = preferences.IsDarkMode;
        if (failed || OptionsValidator.Validate(preferences.Options).Length > 0)
        {
            Diagnostics.Record("Preferences rejected", LogEventLevel.Warning);
            Status = "Could not load saved settings. Using defaults.";
            return;
        }

        _lastValid = preferences.Options;
        Settings = new SettingsViewModel(_lastValid);
    }

    internal Preferences GetPreferences()
    {
        PasswordOptions current = Settings.Read();
        return new Preferences
        {
            Options = OptionsValidator.Validate(current).Length == 0 ? current : _lastValid,
            IsDarkMode = IsDarkMode
        };
    }

    [ObservableProperty] private SettingsViewModel _settings = new();
    [ObservableProperty] private string _output = string.Empty;
    [ObservableProperty] private string _status = string.Empty;
    [ObservableProperty] private string _candidate = string.Empty;
    [ObservableProperty] private string _summary = "No passwords generated";
    [ObservableProperty] private bool _isReady = true;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Theme))]
    private bool _isDarkMode;

    public ThemeVariant Theme => IsDarkMode ? ThemeVariant.Dark : ThemeVariant.Light;

    partial void OnIsDarkModeChanged(bool value) => Diagnostics.Record("Theme changed");

    public bool HasOutput => Output.Length > 0;

    partial void OnOutputChanged(string value) =>
        OnPropertyChanged(nameof(HasOutput));

    [RelayCommand]
    private async Task GenerateAsync()
    {
        Diagnostics.Record(nameof(GenerateCommand));
        try
        {
            PasswordOptions options = Settings.Read();
            Status = OptionsValidator.Validate(options);
            if (Status.Length > 0)
            {
                Diagnostics.Record("Invalid settings", LogEventLevel.Warning);
                Output = string.Empty;
                Summary = "Check settings";
                return;
            }

            _lastValid = options;
            IsReady = false;
            Summary = "Generating…";
            var result = await Task.Run(() => GenerateText(options));
            if (result.Failure != null)
            {
                GenerationFailed(result.Failure);
                return;
            }
            Output = result.Text;
            Summary = options.Count == 1 ? "1 password" : $"{options.Count:N0} passwords";
        }
        catch (Exception exception)
        {
            GenerationFailed(Diagnostics.Capture(exception, nameof(GenerateCommand)));
        }
        finally
        {
            IsReady = true;
        }
    }

    private void GenerationFailed(Incident failure)
    {
        reportError(failure);
        Clear();
        Status = "Could not generate passwords. Please check the settings.";
    }

    private static (string Text, Incident? Failure) GenerateText(PasswordOptions options)
    {
        Diagnostics.Record("Generation worker started", activity: false);
        try
        {
            string[] passwords = PasswordGenerator.Generate(options);
            return (string.Join(Environment.NewLine, passwords), null);
        }
        catch (Exception exception)
        {
            return ("", Diagnostics.Capture(exception, nameof(GenerateCommand)));
        }
    }

    [RelayCommand]
    private void Check()
    {
        Diagnostics.Record(nameof(CheckCommand));
        string message = PasswordValidator.Validate(Candidate, Settings.Read());
        Status = message.Length == 0 ? "Password matches the current settings." : message;
    }

    [RelayCommand]
    private void Clear()
    {
        Diagnostics.Record(nameof(ClearCommand));
        Output = string.Empty;
        Candidate = string.Empty;
        Summary = "No passwords generated";
        Status = string.Empty;
    }

    [RelayCommand]
    private void Reset()
    {
        Diagnostics.Record(nameof(ResetCommand));
        _lastValid = new PasswordOptions();
        Settings = new SettingsViewModel(_lastValid);
        Status = "Default settings restored.";
    }

    [RelayCommand]
    private async Task CopyAsync()
    {
        Diagnostics.Record(nameof(CopyCommand));
        try
        {
            await copy(Output);
            Status = "Copied all passwords to the clipboard.";
        }
        catch (Exception exception)
        {
            reportError(Diagnostics.Capture(exception, nameof(CopyCommand)));
            Status = "Cannot access the clipboard. Select the text and copy manually.";
        }
    }
}
