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
