using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Input;

namespace SalesDashboard.Avalonia;

public partial class LoginWindow : Window
{
    public LoginWindow()
    {
        InitializeComponent();

        var runiLink = this.FindControl<TextBlock>("RuniLink");
        if (runiLink != null)
            runiLink.PointerPressed += (_, e) =>
            {
                if (e.GetCurrentPoint(null).Properties.IsLeftButtonPressed)
                    Process.Start(new ProcessStartInfo("https://www.linkedin.com/company/runi-rw") { UseShellExecute = true });
            };

        var forgotLink = this.FindControl<TextBlock>("ForgotPasswordLink");
        if (forgotLink != null)
            forgotLink.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(null).Properties.IsLeftButtonPressed) return;
                if (DataContext is LoginViewModel vm)
                    vm.ForgotPasswordCommand.Execute(null);
            };
    }
}
