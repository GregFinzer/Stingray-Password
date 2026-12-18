using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Controls.ApplicationLifetimes;
using Stingray.Password.Data;

namespace Stingray.Password.Desktop;

public partial class MainWindow : Window
{
    private const string Folder = "StingrayPassword";
    private const string Filename = "settings.json";

    public MainWindow() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        Folder, Filename)) { }

    public MainWindow(string? settingsPath)
    {
        InitializeComponent();
        var model = new MainViewModel(CopyAsync, async incident => await ShowErrorAsync(incident));
        if (settingsPath != null)
        {
            Incident? settingsError = null;
            string operation = "Loading preferences";
            var file = new SettingsFile<Preferences>(settingsPath, error => settingsError = Diagnostics.Capture(error, operation));
            Diagnostics.Record(operation);
            (Preferences saved, bool failed) = file.Load();
            model.Restore(saved, failed);
            Opened += async (_, _) => { if (settingsError != null) await ShowErrorAsync(settingsError); };
            bool savedOnClose = false;
            Closing += async (_, args) =>
            {
                if (savedOnClose) return;
                savedOnClose = true;
                settingsError = null;
                operation = "Saving preferences";
                Diagnostics.Record(operation);
                file.Save(model.GetPreferences());
                if (settingsError != null)
                {
                    args.Cancel = true;
                    await ShowErrorAsync(settingsError);
                    Close();
                }
            };
        }

        bool editing = false;
        SettingsPanel.LostFocus += (_, _) => editing = false;
        SettingsPanel.AddHandler(TextBox.TextChangedEvent, (_, args) =>
        {
            if (editing || args.Source is not TextBox { IsFocused: true }) return;
            editing = true;
            Diagnostics.Record("Settings field edited");
        });
        SettingsPanel.AddHandler(ComboBox.SelectionChangedEvent, (_, _) =>
        {
            if (IsVisible) Diagnostics.Record("Settings selection changed");
        });
        DataContext = model;
        Diagnostics.Record("MainViewModel activated");
        Opened += async (_, _) =>
        {
            Diagnostics.Record("MainWindow opened");
            await ErrorReport.DetectGraphicsAsync(this);
        };
        Closed += (_, _) => Diagnostics.Record("MainWindow closed");
    }

    private async void ReportError(Exception exception, string operation) =>
        await ShowErrorAsync(Diagnostics.Capture(exception, operation));

    internal Task ShowErrorAsync(Incident incident)
    {
        var desktop = Avalonia.Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime;
        var owner = desktop?.Windows.FirstOrDefault(window => window.IsActive) ?? this;
        return ErrorDialog.ShowAsync(owner, incident);
    }

    private void OpenTarget(string target)
    {
        try { ApplicationServices.Open(target); }
        catch (Exception error) { ReportError(error, "Opening external link"); }
    }

    private void ExitClicked(object? sender, RoutedEventArgs args)
    {
        Diagnostics.Record("Exiting application");
        Close();
    }

    private async void AboutClicked(object? sender, RoutedEventArgs args)
    {
        Diagnostics.Record("Opening About dialog");
        try
        {
            var dialog = new AboutDialog(OpenTarget) { RequestedThemeVariant = RequestedThemeVariant };
            Diagnostics.Record("AboutDialog opened");
            await dialog.ShowDialog(this);
            Diagnostics.Record("AboutDialog closed");
        }
        catch (Exception error) { ReportError(error, "Opening About dialog"); }
    }

    private void HelpClicked(object? sender, RoutedEventArgs args)
    {
        Diagnostics.Record("Opening help");
        OpenTarget(ApplicationServices.Repository + "#" + ApplicationServices.Name.ToLowerInvariant().Replace(' ', '-'));
    }

    private void LogsClicked(object? sender, RoutedEventArgs args)
    {
        Diagnostics.Record("Opening log directory");
        try { ApplicationServices.OpenLogs(); }
        catch (Exception error) { ReportError(error, "Opening log folder"); }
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
