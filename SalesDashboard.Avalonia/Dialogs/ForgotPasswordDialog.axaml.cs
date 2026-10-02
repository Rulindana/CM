using Avalonia.Controls;
using Avalonia.Media;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;
using System.Collections.Generic;

namespace SalesDashboard.Avalonia;

public partial class ForgotPasswordDialog : Window
{
    public ForgotPasswordDialog(SqliteAppDb db)
    {
        InitializeComponent();
        DataContext = new ForgotPasswordDialogViewModel(db, this);
    }
}

internal sealed class ForgotPasswordDialogViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly Window _window;

    private string _techUsername = "";
    private string _techPassword = "";
    private string _newPassword = "";
    private string _message = "";
    private bool _isSuccess;
    private int _selectedAccountIndex = 0;

    // The accounts that can be reset via technician credentials.
    public IReadOnlyList<string> AccountOptions { get; } = new[]
    {
        "Manager",
        "Head Accountant"
    };

    public ForgotPasswordDialogViewModel(SqliteAppDb db, Window window)
    {
        _db = db;
        _window = window;
        ResetCommand = new SimpleCommand(Reset);
        CancelCommand = new SimpleCommand(() => _window.Close(false));
    }

    public string TechUsername
    {
        get => _techUsername;
        set { _techUsername = value; RaisePropertyChanged(); }
    }

    public string TechPassword
    {
        get => _techPassword;
        set { _techPassword = value; RaisePropertyChanged(); }
    }

    public string NewPassword
    {
        get => _newPassword;
        set { _newPassword = value; RaisePropertyChanged(); }
    }

    public string Message
    {
        get => _message;
        private set { _message = value; RaisePropertyChanged(); }
    }

    public IBrush MessageColor => _isSuccess
        ? new SolidColorBrush(Color.Parse("#4CAF50"))
        : new SolidColorBrush(Color.Parse("#E05555"));

    public int SelectedAccountIndex
    {
        get => _selectedAccountIndex;
        set { _selectedAccountIndex = value; RaisePropertyChanged(); }
    }

    public SimpleCommand ResetCommand { get; }
    public SimpleCommand CancelCommand { get; }

    private void Reset()
    {
        _isSuccess = false;

        if (string.IsNullOrWhiteSpace(TechUsername) || string.IsNullOrWhiteSpace(TechPassword))
        {
            Message = "Enter technician username and password.";
            RaisePropertyChanged(nameof(MessageColor));
            return;
        }

        if (string.IsNullOrWhiteSpace(NewPassword))
        {
            Message = "Enter a new password.";
            RaisePropertyChanged(nameof(MessageColor));
            return;
        }

        if (NewPassword.Trim().Length < 4)
        {
            Message = "New password must be at least 4 characters.";
            RaisePropertyChanged(nameof(MessageColor));
            return;
        }

        // Verify technician credentials.
        var (ok, role) = _db.Authenticate(TechUsername.Trim(), TechPassword);
        if (!ok || role != UserRole.Technician)
        {
            Message = "Invalid technician credentials.";
            RaisePropertyChanged(nameof(MessageColor));
            return;
        }

        // Reset the selected account's password.
        var targetRole = SelectedAccountIndex == 0 ? UserRole.CEO : UserRole.HeadAccountant;
        _db.UpdatePasswordByRole(targetRole, NewPassword.Trim());

        _isSuccess = true;
        var accountName = SelectedAccountIndex == 0 ? "Manager" : "Head Accountant";
        Message = $"{accountName} password reset successfully. You can now log in.";
        RaisePropertyChanged(nameof(MessageColor));

        // Auto-close after success.
        ResetCommand.RaiseCanExecuteChanged();
    }
}
