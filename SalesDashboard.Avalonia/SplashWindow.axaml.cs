using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace SalesDashboard.Avalonia;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        Dispatcher.UIThread.Post(() =>
        {
            // Some WMs ignore the initial XAML WindowState; toggling ensures a real maximize.
            WindowState = WindowState.Normal;
            WindowState = WindowState.Maximized;
        }, DispatcherPriority.Background);
    }
}
