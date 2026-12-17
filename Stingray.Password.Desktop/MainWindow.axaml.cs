using Avalonia.Controls;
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
        var model = new MainViewModel(CopyAsync);
        if (settingsPath != null)
        {
            var file = new SettingsFile<Preferences>(settingsPath);
            (Preferences saved, bool failed) = file.Load();
            model.Restore(saved, failed);
            Closed += (_, _) => file.Save(model.GetPreferences());
        }

        DataContext = model;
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
