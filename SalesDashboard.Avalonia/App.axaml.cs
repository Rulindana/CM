using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using System;
using System.Threading.Tasks;

namespace SalesDashboard.Avalonia;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        RequestedThemeVariant = ThemeVariant.Dark;
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var splash = new SplashWindow();
            desktop.MainWindow = splash;

            splash.Show();

            // Keep splash brief; actual initialization happens when MainWindow starts.
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                try
                {
                    var main = new MainWindow();
                    desktop.MainWindow = main;
                    main.Show();
                    splash.Close();

                    _ = Task.Run(() => new MainWindowViewModel())
                        .ContinueWith(t =>
                        {
                            if (t.IsFaulted)
                            {
                                var ex = t.Exception?.GetBaseException() ?? new Exception("Unknown startup error");
                                AppLog.Error("Startup failed while creating MainWindowViewModel", ex);
                                Dispatcher.UIThread.Post(() =>
                                {
                                    main.Content = new TextBlock
                                    {
                                        Text = $"Startup error: {ex.GetType().Name}: {ex.Message}",
                                        TextWrapping = TextWrapping.Wrap,
                                        Margin = new Thickness(20),
                                    };
                                });
                                return;
                            }

                            Dispatcher.UIThread.Post(() => main.DataContext = t.Result);
                        }, TaskScheduler.Default);
                }
                catch (Exception ex)
                {
                    AppLog.Error("Startup failed while showing MainWindow", ex);
                    splash.Close();
                    desktop.MainWindow = new Window
                    {
                        Title = "LedgrFlow - Startup Error",
                        Content = new TextBlock
                        {
                            Text = $"Startup error: {ex.GetType().Name}: {ex.Message}",
                            TextWrapping = TextWrapping.Wrap,
                            Margin = new Thickness(20),
                        }
                    };
                    desktop.MainWindow.Show();
                }
            };
            timer.Start();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
