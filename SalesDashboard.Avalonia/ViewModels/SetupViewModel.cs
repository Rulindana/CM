using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class SetupViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private string _companyName = "";
    private string _headPassword = "";
    private string _ceoPassword = "";
    private string _message = "";

    public SetupViewModel(SqliteAppDb db)
    {
        _db = db;
        _companyName = _db.GetSetting("company.name") ?? "";
        SaveCommand = new SimpleCommand(Save);
    }

    public string CompanyName
    {
        get => _companyName;
        set { _companyName = value; RaisePropertyChanged(); }
    }

    public string HeadPassword
    {
        get => _headPassword;
        set { _headPassword = value; RaisePropertyChanged(); }
    }

    public string CeoPassword
    {
        get => _ceoPassword;
        set { _ceoPassword = value; RaisePropertyChanged(); }
    }

    public string Message
    {
        get => _message;
        private set { _message = value; RaisePropertyChanged(); }
    }

    public SimpleCommand SaveCommand { get; }

    private void Save()
    {
        if (!string.IsNullOrWhiteSpace(CompanyName))
        {
            _db.SetSetting("company.name", CompanyName.Trim());
        }

        if (!string.IsNullOrWhiteSpace(HeadPassword))
        {
            _db.UpdatePassword("head", HeadPassword.Trim());
        }

        if (!string.IsNullOrWhiteSpace(CeoPassword))
        {
            _db.UpdatePassword("ceo", CeoPassword.Trim());
        }

        HeadPassword = "";
        CeoPassword = "";
        Message = "Saved. If you changed passwords, use them on the Login tab.";
    }
}

