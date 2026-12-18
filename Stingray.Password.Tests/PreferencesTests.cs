using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using Stingray.Password.Core;
using Stingray.Password.Desktop;
using Xunit;

namespace Stingray.Password.Tests;

public class PreferencesTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory();
    private string SettingsPath => Path.Combine(_folder.FullName, "settings.json");

    public void Dispose() => _folder.Delete(recursive: true);

    [AvaloniaFact]
    public void DarkModeRestoresOfficeBlueWhenSwitchedOff()
    {
        var window = new MainWindow(SettingsPath);
        window.Show();
        try
        {
            ToggleSwitch toggle = Find<ToggleSwitch>(window);
            Assert.Equal(ThemeVariant.Light, window.ActualThemeVariant);
            toggle.IsChecked = true;
            Assert.Equal(ThemeVariant.Dark, window.ActualThemeVariant);
            Assert.Equal(Color.Parse("#101723"), Background(window));
            toggle.IsChecked = false;
            Assert.Equal(ThemeVariant.Light, window.ActualThemeVariant);
            Assert.Equal(Color.Parse("#B7D2F2"), Background(window));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async Task CloseRestoresOptionsWithoutSavingPasswords()
    {
        var first = new MainWindow(SettingsPath);
        first.Show();
        Find<ToggleSwitch>(first).IsChecked = true;
        ComboBox[] menus = first.GetVisualDescendants().OfType<ComboBox>().ToArray();
        menus[0].SelectedIndex = (int)WordStyles.PopularWords;
        menus[1].SelectedItem = Positions.Left;
        menus[2].SelectedItem = Positions.Right;
        Field(first, "100").Text = "7";
        Field(first, "@!$%+/=~").Text = "#";
        TextBox checker = first.GetVisualDescendants().OfType<TextBox>()
            .Single(box => box.PasswordChar != default);
        checker.Text = "CheckerSecret";
        Button generate = first.GetVisualDescendants().OfType<Button>()
            .Single(button => Equals(button.Content, "Generate Passwords"));
        var command = Assert.IsAssignableFrom<IAsyncRelayCommand>(generate.Command);
        await command.ExecuteAsync(null);
        string[] generated = Output(first).Text!.Split(Environment.NewLine);
        Assert.Equal(7, generated.Length);
        first.Close();

        string json = File.ReadAllText(SettingsPath);
        Assert.DoesNotContain("CheckerSecret", json);
        Assert.DoesNotContain(generated[0], json);
        VerifyRestoredWindow();
    }

    private void VerifyRestoredWindow()
    {
        var second = new MainWindow(SettingsPath);
        second.Show();
        try
        {
            Assert.Equal(ThemeVariant.Dark, second.ActualThemeVariant);
            ComboBox[] menus = second.GetVisualDescendants().OfType<ComboBox>().ToArray();
            Assert.Equal((int)WordStyles.PopularWords, menus[0].SelectedIndex);
            Assert.Equal(Positions.Left, menus[1].SelectedItem);
            Assert.Equal(Positions.Right, menus[2].SelectedItem);
            Assert.NotNull(Field(second, "7"));
            Assert.NotNull(Field(second, "#"));
            Assert.Empty(Output(second).Text!);
        }
        finally
        {
            second.Close();
        }
    }

    [AvaloniaFact]
    public void InvalidEditKeepsPreviouslySavedOptions()
    {
        var first = new MainWindow(SettingsPath);
        first.Show();
        Field(first, "100").Text = "23";
        first.Close();
        var second = new MainWindow(SettingsPath);
        second.Show();
        Field(second, "23").Text = "invalid";
        second.Close();
        var third = new MainWindow(SettingsPath);
        third.Show();
        Assert.NotNull(Field(third, "23"));
        third.Close();
    }

    [AvaloniaFact]
    public void AllWordsStyleIsAvailableAndRestored()
    {
        var first = new MainWindow(SettingsPath);
        first.Show();
        ComboBox style = first.GetVisualDescendants().OfType<ComboBox>().First();
        Assert.Equal("All Words", ((string[])style.ItemsSource!)[(int)WordStyles.AllWords]);
        style.SelectedIndex = (int)WordStyles.AllWords;
        first.Close();

        var second = new MainWindow(SettingsPath);
        second.Show();
        try
        {
            Assert.Equal((int)WordStyles.AllWords,
                second.GetVisualDescendants().OfType<ComboBox>().First().SelectedIndex);
        }
        finally { second.Close(); }
    }

    [AvaloniaFact]
    public void UnreadableRetainsDisabledWordSettings()
    {
        var first = new MainWindow(SettingsPath);
        first.Show();
        Field(first, "3").Text = "5";
        first.GetVisualDescendants().OfType<ComboBox>().First().SelectedIndex =
            (int)WordStyles.Unreadable;
        first.Close();

        var second = new MainWindow(SettingsPath);
        second.Show();
        try
        {
            Assert.False(Field(second, "5").IsEffectivelyEnabled);
            ComboBox style = second.GetVisualDescendants().OfType<ComboBox>().First();
            style.SelectedIndex = (int)WordStyles.PopularWords;
            Assert.True(Field(second, "5").IsEffectivelyEnabled);
        }
        finally
        {
            second.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("broken")]
    [InlineData("{\"Options\": null}")]
    [InlineData("{\"Options\":{\"Count\":-1}}")]
    public void DamagedSettingsFallBackToDefaults(string input)
    {
        File.WriteAllText(SettingsPath, input);
        var window = new MainWindow(SettingsPath);
        window.Show();
        Assert.NotNull(Field(window, "100"));
        Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(),
            block => block.Text?.Contains("Using defaults") == true);
        window.Close();
    }

    private static Color Background(Window window) =>
        Assert.IsAssignableFrom<ISolidColorBrush>(window.Background).Color;

    private static T Find<T>(Window window) where T : Control =>
        window.GetVisualDescendants().OfType<T>().Single();

    private static TextBox Field(Window window, string text) =>
        window.GetVisualDescendants().OfType<TextBox>().Single(box => box.Text == text);

    private static TextBox Output(Window window) =>
        window.GetVisualDescendants().OfType<TextBox>().Single(box => box.IsReadOnly);
}
