using Avalonia.Controls;
using Avalonia.Interactivity;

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
        WindowState = WindowState.Maximized;
    }
}
