using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace Stingray.Password.Desktop;

internal sealed class ErrorDialog : Window
{
    private static bool _showing;
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };

    internal static async Task ShowAsync(Window owner, Incident incident)
    {
        if (_showing) return;
        _showing = true;
        try
        {
            var dialog = new ErrorDialog(incident, owner, ApplicationServices.Open);
            Diagnostics.Record("ErrorDialog opened");
            await dialog.ShowDialog(owner);
            Diagnostics.Record("ErrorDialog closed");
        }
        catch (Exception error) { Diagnostics.Capture(error, "Displaying error dialog"); }
        finally { _showing = false; }
    }

    internal ErrorDialog(Incident incident, Window owner, Action<string> open)
    {
        Title = "Application error";
        RequestedThemeVariant = owner.ActualThemeVariant;
        Width = 740;
        Height = 620;
        MinWidth = 380;
        MinHeight = 320;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        string details = ErrorReport.Build(incident, owner);
        var panel = new StackPanel { Margin = new Thickness(20), Spacing = 10 };
        Content = new ScrollViewer { Content = panel };
        panel.Children.Add(new TextBlock
        {
            Text = incident.Fatal ? "The application needs to close" : "An error occurred",
            FontSize = 24, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap
        });
        panel.Children.Add(new TextBlock
        {
            Text = $"{incident.Operation} failed. You can add context below. Leave out passwords and personal information. " +
                "Review the report before sharing. GitHub opens a blank form and nothing is uploaded automatically.",
            TextWrapping = TextWrapping.Wrap
        });
        var doing = Field("What were you doing? (optional)");
        var expected = Field("What did you expect to happen? (optional)");
        panel.Children.Add(new TextBlock { Text = "Can you reproduce the error?" });
        var frequency = new ComboBox
        {
            ItemsSource = new[] { "Unknown", "Always", "Sometimes", "Only Once" }, SelectedIndex = 0
        };
        panel.Children.Add(frequency);
        var preview = new TextBox
        {
            IsReadOnly = true, AcceptsReturn = true, Height = 210, IsVisible = false,
            TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top
        };
        ScrollViewer.SetVerticalScrollBarVisibility(preview, ScrollBarVisibility.Auto);
        string Report() => ErrorReport.WithDescription(details, doing.Text, expected.Text,
            frequency.SelectedItem as string ?? "Unknown");
        void Refresh()
        {
            if (preview.IsVisible) preview.Text = Report();
        }
        doing.TextChanged += (_, _) => Refresh();
        expected.TextChanged += (_, _) => Refresh();
        frequency.SelectionChanged += (_, _) => Refresh();
        var toggle = new Button { Content = "Show Details" };
        toggle.Click += (_, _) =>
        {
            preview.IsVisible = !preview.IsVisible;
            toggle.Content = preview.IsVisible ? "Hide Details" : "Show Details";
            Refresh();
        };
        panel.Children.Add(toggle);
        panel.Children.Add(preview);
        var actions = new WrapPanel();
        panel.Children.Add(actions);
        AddAction("Copy Error Report", async () =>
        {
            if (Clipboard == null) throw new InvalidOperationException("Clipboard unavailable.");
            await Clipboard.SetTextAsync(Report());
            _status.Text = "Report copied.";
        });
        AddAction("Save Error Report", async () =>
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Save Error Report", DefaultExtension = "md",
                SuggestedFileName = $"Stingray-{incident.Id}.md",
                FileTypeChoices = [new FilePickerFileType("Markdown") { Patterns = ["*.md"] }]
            });
            if (file == null) return;
            using (file)
            {
                await using var stream = await file.OpenWriteAsync();
                await WriteReportAsync(stream, Report());
            }
            _status.Text = "Report saved.";
        });
        AddAction("Report Issue on GitHub", () => Open(ApplicationServices.Repository + "/issues/new/choose"));
        AddAction("View Log File", () => Open(ApplicationServices.LatestLog()));
        AddAction("Open Log Folder", () =>
        {
            ApplicationServices.OpenLogs();
            return Task.CompletedTask;
        });
        panel.Children.Add(_status);
        var dismiss = DialogControls.Ok(Close);
        if (incident.Fatal) dismiss.Content = "Exit Application";
        panel.Children.Add(dismiss);

        Task Open(string target)
        {
            open(target);
            return Task.CompletedTask;
        }

        TextBox Field(string label)
        {
            panel.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap });
            var field = new TextBox { MaxLength = 1500, TextWrapping = TextWrapping.Wrap, MaxHeight = 80 };
            panel.Children.Add(field);
            return field;
        }

        void AddAction(string label, Func<Task> run)
        {
            var button = new Button { Content = label, Margin = new Thickness(0, 0, 8, 8) };
            button.Click += async (_, _) =>
            {
                button.IsEnabled = false;
                _status.Text = "";
                try { await run(); }
                catch (Exception error)
                {
                    Diagnostics.Capture(error, label);
                    _status.Text = $"{label} failed.";
                }
                finally { button.IsEnabled = true; }
            };
            actions.Children.Add(button);
        }
    }

    internal static async Task WriteReportAsync(Stream stream, string report)
    {
        if (stream.CanSeek)
        {
            stream.SetLength(0);
            stream.Position = 0;
        }
        await using var writer = new StreamWriter(stream, leaveOpen: true);
        await writer.WriteAsync(report);
    }
}
