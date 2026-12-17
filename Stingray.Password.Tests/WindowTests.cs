using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using Stingray.Password.Desktop;
using Stingray.Password.Tests;
using Xunit;

[assembly: AvaloniaTestApplication(typeof(TestApplication))]

namespace Stingray.Password.Tests;

public static class TestApplication
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

public class WindowTests
{
    [AvaloniaFact]
    public async Task GeneratesDefaultBatchAndClearsOutput()
    {
        var window = new MainWindow(null);
        window.Show();
        try
        {
            IEnumerable<Control> controls = window.GetVisualDescendants().OfType<Control>();
            Button generate = FindButton(controls, "Generate passwords");
            var command = Assert.IsAssignableFrom<IAsyncRelayCommand>(generate.Command);
            await command.ExecuteAsync(null);
            TextBox output = controls.OfType<TextBox>().Single(box => box.IsReadOnly);
            Assert.Equal(100, output.Text?.Split('\n').Length);
            FindButton(controls, "Clear").Command!.Execute(null);
            Assert.Empty(output.Text!);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task InvalidTextShowsFeedbackInsteadOfUsingLastValidNumber()
    {
        var window = new MainWindow(null);
        window.Show();
        try
        {
            IEnumerable<Control> controls = window.GetVisualDescendants().OfType<Control>();
            TextBox length = controls.OfType<TextBox>().Single(box => box.Text == "15");
            length.Text = "not a number";
            Button generate = FindButton(controls, "Generate passwords");
            var command = Assert.IsAssignableFrom<IAsyncRelayCommand>(generate.Command);
            await command.ExecuteAsync(null);
            Assert.Contains(controls.OfType<TextBlock>(),
                label => label.Text?.StartsWith("Length must be") == true);
            FindButton(controls, "Reset settings").Command!.Execute(null);
            Assert.Equal("15", length.Text);
        }
        finally
        {
            window.Close();
        }
    }

    private static Button FindButton(IEnumerable<Control> controls, string label) =>
        controls.OfType<Button>().Single(button => label.Equals(button.Content));
}
