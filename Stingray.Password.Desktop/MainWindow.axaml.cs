using Avalonia.Controls;

namespace Stingray.Password.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel(async text =>
        {
            if (Clipboard == null)
            {
                throw new InvalidOperationException("Clipboard unavailable.");
            }

            await Clipboard.SetTextAsync(text);
        });
    }
}
