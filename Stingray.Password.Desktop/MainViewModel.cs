using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Stingray.Password.Core;
using Serilog;

namespace Stingray.Password.Desktop;

internal sealed partial class MainViewModel(Func<string, Task> copy, Action<Exception> reportError) : ObservableObject
{
    private PasswordOptions _lastValid = new();

    internal void Restore(Preferences preferences, bool failed)
    {
        IsDarkMode = preferences.IsDarkMode;
        if (failed || OptionsValidator.Validate(preferences.Options).Length > 0)
        {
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

    public bool HasOutput => Output.Length > 0;

    partial void OnOutputChanged(string value) =>
        OnPropertyChanged(nameof(HasOutput));

    [RelayCommand]
    private async Task GenerateAsync()
    {
        Log.Information("Generating passwords");
        PasswordOptions options = Settings.Read();
        Status = OptionsValidator.Validate(options);
        if (Status.Length > 0)
        {
            Output = string.Empty;
            Summary = "Check settings";
            return;
        }

        _lastValid = options;
        IsReady = false;
        try
        {
            Summary = "Generating…";
            Output = await Task.Run(() => GenerateText(options));
            Summary = options.Count == 1 ? "1 password" : $"{options.Count:N0} passwords";
        }
        catch (Exception exception)
        {
            reportError(exception);
            Clear();
            Status = "Could not generate passwords. Please check the settings.";
        }
        finally
        {
            IsReady = true;
        }
    }

    private static string GenerateText(PasswordOptions options)
    {
        string[] passwords = PasswordGenerator.Generate(options);
        return string.Join(Environment.NewLine, passwords);
    }

    [RelayCommand]
    private void Check()
    {
        Log.Information("Checking password");
        string message = PasswordValidator.Validate(Candidate, Settings.Read());
        Status = message.Length == 0 ? "Password matches the current settings." : message;
    }

    [RelayCommand]
    private void Clear()
    {
        Log.Information("Clearing generated passwords");
        Output = string.Empty;
        Candidate = string.Empty;
        Summary = "No passwords generated";
        Status = string.Empty;
    }

    [RelayCommand]
    private void Reset()
    {
        Log.Information("Resetting settings");
        _lastValid = new PasswordOptions();
        Settings = new SettingsViewModel(_lastValid);
        Status = "Default settings restored.";
    }

    [RelayCommand]
    private async Task CopyAsync()
    {
        Log.Information("Copying generated passwords");
        try
        {
            await copy(Output);
            Status = "Copied all passwords to the clipboard.";
        }
        catch (Exception exception)
        {
            reportError(exception);
            Status = "Cannot access the clipboard. Select the text and copy manually.";
        }
    }
}
