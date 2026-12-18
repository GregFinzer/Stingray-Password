using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Stingray.Password.Desktop;

internal sealed class AboutDialog : Window
{
    internal AboutDialog(Action<string> open)
    {
        Title = "About";
        Width = 440;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var content = new StackPanel { Margin = new Thickness(24), Spacing = 12 };
        content.Children.Add(new TextBlock
        {
            Text = ApplicationServices.Name, FontSize = 28, FontWeight = FontWeight.SemiBold
        });
        content.Children.Add(new TextBlock
        {
            Text = $"{ApplicationServices.Name} {ApplicationServices.Version}"
        });
        content.Children.Add(DialogControls.Link("License", ApplicationServices.Repository + "/blob/main/LICENSE", open));
        content.Children.Add(DialogControls.Link("Website", ApplicationServices.Repository, open));
        var ok = DialogControls.Ok(Close);
        content.Children.Add(ok);
        Content = content;
    }
}

internal sealed class ErrorDialog : Window
{
    internal ErrorDialog(Exception exception, Action<string> open)
    {
        Title = "Error";
        Width = 650;
        Height = 460;
        MinWidth = 400;
        MinHeight = 300;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        string details = ApplicationServices.ErrorDetails(exception);
        var grid = new Grid
        {
            Margin = new Thickness(20), RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto"),
            RowSpacing = 12
        };
        grid.Children.Add(new TextBlock { Text = "An error occurred", FontSize = 24, FontWeight = FontWeight.SemiBold });
        var text = new TextBox
        {
            Text = details, IsReadOnly = true, AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap, VerticalContentAlignment = VerticalAlignment.Top
        };
        ScrollViewer.SetVerticalScrollBarVisibility(text, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto);
        Grid.SetRow(text, 1);
        grid.Children.Add(text);
        var issue = DialogControls.Link("Report an issue", ApplicationServices.Repository + "/issues", open);
        Grid.SetRow(issue, 2);
        grid.Children.Add(issue);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        var copy = new Button { Content = "Copy to Clipboard" };
        copy.Click += async (_, _) =>
        {
            try
            {
                if (Clipboard != null) await Clipboard.SetTextAsync(details);
            }
            catch (Exception error) { Serilog.Log.Error(error, "Could not copy error details"); }
        };
        buttons.Children.Add(copy);
        buttons.Children.Add(DialogControls.Ok(Close));
        Grid.SetRow(buttons, 3);
        grid.Children.Add(buttons);
        Content = grid;
    }
}

internal static class DialogControls
{
    internal static HyperlinkButton Link(string label, string url, Action<string> open)
    {
        var link = new HyperlinkButton { Content = label };
        link.Click += (_, _) => open(url);
        return link;
    }

    internal static Button Ok(Action close)
    {
        var button = new Button { Content = "OK", HorizontalAlignment = HorizontalAlignment.Right, IsDefault = true };
        button.Click += (_, _) => close();
        return button;
    }
}
