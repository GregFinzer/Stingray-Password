using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Input.Platform;
using Avalonia.VisualTree;
using Stingray.Password.Desktop;
using Xunit;

namespace Stingray.Password.Tests;

public class ErrorReportTests
{
    [Fact]
    public void AggregateReportKeepsSourceLinesButExcludesPrivateData()
    {
        const string secret = "PRIVATE-SAMPLE";
        Exception first;
        try { throw new IOException(@"C:\Users\PRIVATE-SAMPLE\settings.json"); }
        catch (IOException error) { first = error; }
        first.Source = secret;
        first.Data[secret] = secret;
        var group = new AggregateException(secret, first, new ArgumentException(secret));
        Incident incident = Diagnostics.Capture(group, "Loading preferences", fatal: true);
        string report = ErrorReport.Build(incident, null);
        Assert.DoesNotContain(secret, report);
        Assert.DoesNotContain(Path.GetFullPath("."), report);
        Assert.Contains("System.IO.IOException", report);
        Assert.Contains("System.ArgumentException", report);
        Assert.Matches(@"ErrorReportTests.cs:line [1-9]", report);
        Assert.Contains(incident.Id.ToString(), report);
        Assert.Contains("Fatal Exception: True", report);
        Assert.Contains("Exception Data: 1", report);
        Assert.Contains(".NET Runtime:", report);
        Assert.Contains("Avalonia Version:", report);
        Assert.Contains("Git Commit SHA:", report);
    }

    [Fact]
    public async Task SavingReplacesExistingContentAndPreservesUnicode()
    {
        using var stream = new MemoryStream();
        stream.SetLength(4096);
        const string report = "# Application Error Report\n\nRésumé";
        await ErrorDialog.WriteReportAsync(stream, report);
        Assert.Equal(report, System.Text.Encoding.UTF8.GetString(stream.ToArray()));
    }

    [AvaloniaFact]
    public async Task ConcurrentFailuresDoNotOpenRecursiveDialogs()
    {
        var owner = new MainWindow(null);
        owner.Show();
        try
        {
            var incident = Diagnostics.Capture(new IOException(), "Loading preferences");
            var showing = ErrorDialog.ShowAsync(owner, incident);
            var dialog = Assert.IsType<ErrorDialog>(Assert.Single(owner.OwnedWindows));
            Assert.True(ErrorDialog.ShowAsync(owner, incident).IsCompleted);
            Assert.Single(owner.OwnedWindows);
            dialog.Close();
            await showing;
        }
        finally { owner.Close(); }
    }

    [Fact]
    public void IncidentFreezesBoundedHistoriesInChronologicalOrder()
    {
        for (int i = 0; i < 215; i++) Diagnostics.Record($"Test event {i:D3}");
        var incident = Diagnostics.Capture(new InvalidOperationException(), "Test failure");
        Diagnostics.Record("Later event");
        Assert.Equal(100, incident.Activity.Split('\n').Length);
        Assert.Equal(200, incident.Logs.Split('\n').Length);
        Assert.DoesNotContain("Test event 000", incident.Logs);
        Assert.DoesNotContain("Later event", incident.Activity);
        Assert.Contains("Test failure", incident.Activity.Split('\n')[^1]);
        Assert.True(incident.Logs.IndexOf("Test event 201", StringComparison.Ordinal) <
                    incident.Logs.IndexOf("Test event 214", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Authorization: Bearer PRIVATE-SAMPLE")]
    [InlineData("password = PRIVATE-SAMPLE")]
    [InlineData("API key: PRIVATE-SAMPLE")]
    [InlineData("access_token=PRIVATE-SAMPLE")]
    [InlineData("Server=PRIVATE-SAMPLE;Database=demo")]
    [InlineData("PRIVATE-SAMPLE@example.org")]
    [InlineData("/home/PRIVATE-SAMPLE/test")]
    [InlineData(@"C:\Users\PRIVATE-SAMPLE\test")]
    public void DescriptionFiltersCommonSecrets(string value)
    {
        string report = ErrorReport.WithDescription("details", value, value, "Sometimes");
        Assert.DoesNotContain("PRIVATE-SAMPLE", report);
        Assert.Contains("[redacted]", report);
    }

    [AvaloniaFact]
    public async Task PreviewAndClipboardUseSameIncidentAndGithubReceivesNoData()
    {
        var owner = new MainWindow(null);
        owner.Show();
        var opened = new List<string>();
        var incident = Diagnostics.Capture(new InvalidOperationException("Clipboard unavailable."), "CopyCommand");
        var dialog = new ErrorDialog(incident, owner, opened.Add);
        dialog.Show(owner);
        try
        {
            var controls = dialog.GetVisualDescendants().OfType<Control>().ToArray();
            var fields = controls.OfType<TextBox>().Where(t => !t.IsReadOnly).ToArray();
            fields[0].Text = "Clicked Copy";
            fields[1].Text = "Clipboard populated";
            controls.OfType<ComboBox>().Single().SelectedIndex = 1;
            var preview = controls.OfType<TextBox>().Single(t => t.IsReadOnly);
            Assert.False(preview.IsVisible);
            Click("Show Details");
            Assert.Contains("Clicked Copy", preview.Text);
            Assert.Contains("Clipboard populated", preview.Text);
            Assert.Contains("Reproducibility: Always", preview.Text);
            Assert.Contains("Active View Model: MainViewModel", preview.Text);
            Assert.Contains("Current Operation: CopyCommand", preview.Text);
            Assert.Contains(incident.Id.ToString(), preview.Text);
            Click("Copy Error Report");
            Assert.Equal(preview.Text, await dialog.Clipboard!.TryGetTextAsync());
            Click("Hide Details");
            Assert.False(preview.IsVisible);
            Assert.Empty(opened);
            Click("Report Issue on GitHub");
            Assert.Equal(ApplicationServices.Repository + "/issues/new/choose", Assert.Single(opened));
            Click("OK");
            Assert.False(dialog.IsVisible);

            void Click(string label) => controls.OfType<Button>().Single(b => Equals(b.Content, label))
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        finally
        {
            dialog.Close();
            owner.Close();
        }
    }
}
