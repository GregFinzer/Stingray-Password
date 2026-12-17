using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Stingray.Password.Core;

namespace Stingray.Password.Desktop;

internal sealed partial class MainViewModel(Func<string, Task> copy) : ObservableObject
{
    [ObservableProperty] private SettingsViewModel _settings = new();
    [ObservableProperty] private string _output = string.Empty;
    [ObservableProperty] private string _status = string.Empty;
    [ObservableProperty] private string _candidate = string.Empty;
    [ObservableProperty] private string _summary = "No passwords generated";
    [ObservableProperty] private bool _isReady = true;

    public bool HasOutput => Output.Length > 0;

    partial void OnOutputChanged(string value) =>
        OnPropertyChanged(nameof(HasOutput));

    [RelayCommand]
    private async Task GenerateAsync()
    {
        PasswordOptions options = Settings.Read();
        Status = OptionsValidator.Validate(options);
        if (Status.Length > 0)
        {
            Output = string.Empty;
            Summary = "Check settings";
            return;
        }

        IsReady = false;
        try
        {
            Summary = "Generating…";
            Output = await Task.Run(() => GenerateText(options));
            Summary = options.Count == 1 ? "1 password" : $"{options.Count:N0} passwords";
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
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
        string message = PasswordValidator.Validate(Candidate, Settings.Read());
        Status = message.Length == 0 ? "Password matches the current settings." : message;
    }

    [RelayCommand]
    private void Clear()
    {
        Output = string.Empty;
        Candidate = string.Empty;
        Summary = "No passwords generated";
        Status = string.Empty;
    }

    [RelayCommand]
    private void Reset()
    {
        Settings = new SettingsViewModel();
        Status = "Default settings restored.";
    }

    [RelayCommand]
    private async Task CopyAsync()
    {
        try
        {
            await copy(Output);
            Status = "Copied all passwords to the clipboard.";
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            Status = "Cannot access the clipboard. Select the text and copy manually.";
        }
    }
}
