using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Stingray.Password.Desktop;
using Xunit;

namespace Stingray.Password.Tests;

public class DialogTests
{
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void AboutFollowsMainWindowTheme(bool darkMode)
    {
        var window = new MainWindow(null);
        window.Show();
        try
        {
            window.GetVisualDescendants().OfType<ToggleSwitch>().Single().IsChecked = darkMode;
            MenuItem about = window.GetLogicalDescendants().OfType<MenuItem>()
                .Single(item => Equals(item.Header, "About"));
            about.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            var dialog = Assert.IsType<AboutDialog>(window.OwnedWindows.Single());
            Assert.Equal(darkMode ? ThemeVariant.Dark : ThemeVariant.Light, dialog.ActualThemeVariant);
            dialog.Close();
        }
        finally { window.Close(); }
    }

    [AvaloniaFact]
    public void AboutShowsIdentityAndOpensRepositoryLinks()
    {
        var opened = new List<string>();
        var dialog = new AboutDialog(opened.Add);
        dialog.Show();
        try
        {
            var controls = dialog.GetVisualDescendants().OfType<Control>().ToArray();
            Assert.Contains(controls.OfType<TextBlock>(), block => block.Text == ApplicationServices.Name);
            Assert.Contains(controls.OfType<TextBlock>(),
                block => block.Text == $"{ApplicationServices.Name} {ApplicationServices.Version}");
            foreach (HyperlinkButton link in controls.OfType<HyperlinkButton>())
                link.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Contains(ApplicationServices.Repository + "/blob/main/LICENSE", opened);
            Assert.Contains(ApplicationServices.Repository, opened);
            controls.OfType<Button>().Single(button => Equals(button.Content, "OK"))
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.False(dialog.IsVisible);
        }
        finally { dialog.Close(); }
    }

    [Fact]
    public void ErrorDetailsIncludeEnvironmentAndInnerException()
    {
        Exception error;
        try { throw new InvalidOperationException("outer", new ArgumentException("Expected a settings object.")); }
        catch (Exception caught) { error = caught; }
        string details = ErrorReport.Build(Diagnostics.Capture(error, "Test"), null);
        Assert.Contains(ApplicationServices.Name, details);
        Assert.Contains(ApplicationServices.Version, details);
        Assert.Contains("Operating system version:", details);
        Assert.Contains("Culture:", details);
        Assert.Contains("System.InvalidOperationException", details);
        Assert.Contains("System.ArgumentException", details);
        Assert.Contains("Exception Message: Expected a settings object.", details);
        Assert.Contains(nameof(ErrorDetailsIncludeEnvironmentAndInnerException), details);
    }
}
