using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class LoginViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private string _username = "";
    private string _password = "";
    private string _message = "";

    public LoginViewModel(SqliteAppDb db, Action<UserRole> onSignedIn)
    {
        _db = db;
        SignInCommand = new SimpleCommand(() =>
        {
            try
            {
                var (ok, role) = _db.Authenticate(Username.Trim(), Password);
                Message = ok ? $"Signed in as {role}." : "Invalid username/password.";
                if (ok)
                {
                    onSignedIn(role);
                }
            }
            catch (Exception ex)
            {
                Message = $"Login error: {ex.GetType().Name}: {ex.Message}";
            }
        });
    }

    public bool IsSignedIn { get; private set; }

    public string Username
    {
        get => _username;
        set { _username = value; RaisePropertyChanged(); }
    }

    public string Password
    {
        get => _password;
        set { _password = value; RaisePropertyChanged(); }
    }

    public string Message
    {
        get => _message;
        set { _message = value; RaisePropertyChanged(); }
    }

    public SimpleCommand SignInCommand { get; }

    public void MarkSignedIn()
    {
        IsSignedIn = true;
        RaisePropertyChanged(nameof(IsSignedIn));
    }
}
