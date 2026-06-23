using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using System;
using System.IO;

namespace SalesDashboard.Avalonia;

public partial class SplashWindow : Window
{
    public SplashWindow()
        : this(null, null)
    {
    }

    public SplashWindow(string? companyName = null, string? companyLogoPath = null)
    {
        InitializeComponent();
        if (!string.IsNullOrWhiteSpace(companyName))
        {
            Title = companyName.Trim();
            BrandText.Text = companyName.Trim();
        }

        BrandImage.Source = LoadLogo(companyLogoPath);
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

    private static Bitmap? LoadLogo(string? companyLogoPath)
    {
        if (!string.IsNullOrWhiteSpace(companyLogoPath) && File.Exists(companyLogoPath))
        {
            try
            {
                using var stream = File.OpenRead(companyLogoPath);
                return new Bitmap(stream);
            }
            catch
            {
                // Fall back to the bundled logo.
            }
        }

        try
        {
            using var stream = global::Avalonia.Platform.AssetLoader.Open(new Uri("avares://LedgrFlow/Assets/logo.png"));
            return new Bitmap(stream);
        }
        catch
        {
            return null;
        }
    }
}
