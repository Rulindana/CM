using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class FirstRunWizardViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private string _ceoPassword = "";
    private string _accountantPassword = "";
    private string _message = "";

    public FirstRunWizardViewModel(SqliteAppDb db)
    {
        _db = db;
        SaveCeoCommand = new SimpleCommand(SaveCeo);
        SaveAccountantCommand = new SimpleCommand(SaveAccountant);
    }

    public string CeoPassword
    {
        get => _ceoPassword;
        set { _ceoPassword = value; RaisePropertyChanged(); }
    }

    public string AccountantPassword
    {
        get => _accountantPassword;
        set { _accountantPassword = value; RaisePropertyChanged(); }
    }

    public string Message
    {
        get => _message;
        private set { _message = value; RaisePropertyChanged(); }
    }

    public SimpleCommand SaveCeoCommand { get; }
    public SimpleCommand SaveAccountantCommand { get; }

    public void EnsureSeedUsers()
    {
        if (!_db.HasAnyUsers())
        {
            _db.EnsureUser("manager", "change-me", UserRole.CEO);
            _db.EnsureUser("accountant", "change-me", UserRole.HeadAccountant);
        }
        _db.UpsertUser("runirwanda@gmail.com", "Runi#123", UserRole.Technician);
    }

    private void SaveCeo()
    {
        if (string.IsNullOrWhiteSpace(CeoPassword))
        {
            Message = "Enter a Manager password.";
            return;
        }

        _db.UpdatePassword("manager", CeoPassword.Trim());
        _db.SetSetting("setup.manager.done", "1");
        CeoPassword = "";
        Message = "Manager password saved.";
    }

    private void SaveAccountant()
    {
        if (string.IsNullOrWhiteSpace(AccountantPassword))
        {
            Message = "Enter an accountant password.";
            return;
        }

        _db.UpdatePassword("accountant", AccountantPassword.Trim());
        _db.SetSetting("setup.accountant.done", "1");
        AccountantPassword = "";
        Message = "Accountant password saved.";
    }

    public bool IsCeoDone => _db.GetSetting("setup.manager.done") == "1";
    public bool IsAccountantDone => _db.GetSetting("setup.accountant.done") == "1";

    public void MarkSetupComplete()
    {
        _db.SetSetting("setup.completed", "1");
    }
}
