using Avalonia.Controls;
using Avalonia.Interactivity;
using Serilog;
using Stingray.Password.Data;

namespace Stingray.Password.Desktop;

public partial class MainWindow : Window
{
    private bool _showingError;
    private const string Folder = "StingrayPassword";
    private const string Filename = "settings.json";

    public MainWindow() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Folder, Filename)) { }

    public MainWindow(string? settingsPath)
    {
        InitializeComponent();
        var model = new MainViewModel(CopyAsync, ReportError);
        if (settingsPath != null)
        {
            Exception? settingsError = null;
            var file = new SettingsFile<Preferences>(settingsPath, error => settingsError = error);
            Log.Information("Loading preferences");
            (Preferences saved, bool failed) = file.Load();
            model.Restore(saved, failed);
            Opened += (_, _) => { if (settingsError != null) ReportError(settingsError); };
            bool savedOnClose = false;
            Closing += async (_, args) =>
            {
                if (savedOnClose) return;
                savedOnClose = true;
                settingsError = null;
                Log.Information("Saving preferences");
                file.Save(model.GetPreferences());
                if (settingsError != null)
                {
                    args.Cancel = true;
                    await ShowErrorAsync(settingsError);
                    Close();
                }
            };
        }

        DataContext = model;
    }

    internal async void ReportError(Exception exception) => await ShowErrorAsync(exception);

    private async Task ShowErrorAsync(Exception exception)
    {
        Log.Error(exception, "Application operation failed");
        if (_showingError) return;
        _showingError = true;
        try { await new ErrorDialog(exception, OpenTarget).ShowDialog(this); }
        catch (Exception dialogError) { Log.Error(dialogError, "Could not display error dialog"); }
        finally { _showingError = false; }
    }

    private void OpenTarget(string target)
    {
        try { ApplicationServices.Open(target); }
        catch (Exception error) { ReportError(error); }
    }

    private void ExitClicked(object? sender, RoutedEventArgs args)
    {
        Log.Information("Exiting application");
        Close();
    }

    private async void AboutClicked(object? sender, RoutedEventArgs args)
    {
        Log.Information("Opening About dialog");
        try
        {
            throw new ApplicationException("This is a test exception for the About dialog.");
            var dialog = new AboutDialog(OpenTarget) { RequestedThemeVariant = RequestedThemeVariant };
            await dialog.ShowDialog(this);
        }
        catch (Exception error) { ReportError(error); }
    }

    private void HelpClicked(object? sender, RoutedEventArgs args)
    {
        Log.Information("Opening help");
        OpenTarget(ApplicationServices.Repository + "#" + ApplicationServices.Name.ToLowerInvariant().Replace(' ', '-'));
    }

    private void LogsClicked(object? sender, RoutedEventArgs args)
    {
        Log.Information("Opening log directory");
        try { ApplicationServices.OpenLogs(); }
        catch (Exception error) { ReportError(error); }
    }

    /// <exception cref="InvalidOperationException">No system clipboard.</exception>
    private async Task CopyAsync(string text)
    {
        if (Clipboard == null)
        {
            throw new InvalidOperationException("Clipboard unavailable.");
        }

        await Clipboard.SetTextAsync(text);
    }
}
