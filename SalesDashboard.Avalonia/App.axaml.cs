using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using System;
using System.Linq;
using System.Threading.Tasks;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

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
            // Show splash FIRST — before any DB work or login.
            var splash = new SplashWindow();
            desktop.MainWindow = splash;
            splash.Show();

            splash.OnFinished = () =>
            {
                Dispatcher.UIThread.Post(() =>
                {
                    // IMPORTANT: BootApp must set desktop.MainWindow to the next window
                    // BEFORE splash.Close() is called — otherwise Avalonia shuts down
                    // when the MainWindow closes with no replacement.
                    BootApp(desktop, splash);
                });
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static void BootApp(IClassicDesktopStyleApplicationLifetime desktop, Window splash)
    {
        var registryDbPath = AppDbPath.GetRegistryDbPath();
        var registry = new CompanyRegistryDb(registryDbPath);
        registry.Initialize();

        var defaultDbPath = AppDbPath.GetDefaultDbPath();
        var defaultDb = new SqliteAppDb(defaultDbPath);
        defaultDb.Initialize();

        if (!registry.ListCompanies().Any())
        {
            var companyName = defaultDb.GetSetting("company.name") ?? "Company";
            var category = defaultDb.GetSetting("business.category") ?? BusinessCategory.RestaurantCoffee.ToString();
            registry.InsertCompany(companyName, category, defaultDbPath, active: true);
        }

        var activeCompany = registry.GetActiveCompany() ?? registry.ListCompanies().FirstOrDefault();
        var dbPath = activeCompany?.DbPath ?? defaultDbPath;
        var db = new SqliteAppDb(dbPath);
        db.Initialize();

        // First install / new PC flow: require initial setup before login.
        if (db.GetSetting("setup.completed") != "1")
        {
            var setupVm = new FirstRunSetupViewModel(db);
            setupVm.EnsureSeedUsers();
            var setupWindow = new FirstRunSetupWindow { DataContext = setupVm };
            // Set new MainWindow BEFORE closing splash
            desktop.MainWindow = setupWindow;
            setupWindow.Show();
            splash.Close();

            void OnSetupClosed(object? _, EventArgs __) => desktop.Shutdown();
            setupWindow.Closed += OnSetupClosed;

            setupVm.RequestClose += ok =>
            {
                if (!ok)
                {
                    desktop.Shutdown();
                    return;
                }
                StartLogin(desktop, dbPath, registryDbPath);
                setupWindow.Closed -= OnSetupClosed;
                setupWindow.Close();
            };

            return;
        }

        StartLogin(desktop, dbPath, registryDbPath, splash);
    }

    private static void StartLogin(IClassicDesktopStyleApplicationLifetime desktop, string dbPath, string registryDbPath, Window? splashToClose = null)
    {
        var db = new SqliteAppDb(dbPath);
        UserRole? signedInRole = null;
        var loginVm = new LoginViewModel(db, role => signedInRole = role);

        var login = new LoginWindow { DataContext = loginVm };
        // Set new MainWindow BEFORE closing splash so Avalonia doesn't shut down
        desktop.MainWindow = login;
        login.Show();
        splashToClose?.Close();

        loginVm.RequestForgotPassword += () =>
        {
            var dialog = new ForgotPasswordDialog(db);
            dialog.ShowDialog(login);
        };

        loginVm.RequestClose += (ok, role) =>
        {
            if (!ok || role is null)
            {
                desktop.Shutdown();
                return;
            }
            signedInRole = role;

            _ = Task.Run(() => new MainWindowViewModel(dbPath, registryDbPath))
                .ContinueWith(t =>
                {
                    if (t.IsFaulted)
                    {
                        var ex = t.Exception?.GetBaseException() ?? new Exception("Unknown startup error");
                        AppLog.Error("Startup failed while creating MainWindowViewModel", ex);
                        return;
                    }

                    Dispatcher.UIThread.Post(() =>
                    {
                        var main = new MainWindow { DataContext = t.Result };
                        desktop.MainWindow = main;
                        t.Result.CompanySwitchRequested += newDbPath =>
                        {
                            Dispatcher.UIThread.Post(() =>
                            {
                                if (desktop.MainWindow is Window current) current.Close();
                                StartLogin(desktop, newDbPath, registryDbPath);
                            });
                        };
                        t.Result.LogoutRequested += () =>
                        {
                            Dispatcher.UIThread.Post(() =>
                            {
                                if (desktop.MainWindow is Window current) current.Close();
                                StartLogin(desktop, dbPath, registryDbPath);
                            });
                        };
                        main.Show();
                        login.Close();
                        t.Result.ForceSignIn(signedInRole!.Value);
                    });
                }, TaskScheduler.Default);
        };

        login.Closed += (_, _) =>
        {
            // If user closes login without success -> exit.
            if (signedInRole is null)
            {
                desktop.Shutdown();
            }
        };
    }
}
