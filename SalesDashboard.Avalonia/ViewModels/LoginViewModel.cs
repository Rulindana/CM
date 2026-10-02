using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class LoginViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private string _username = "";
    private string _password = "";
    private string _message = "";
    private int _attemptsRemaining = 3;

    public LoginViewModel(SqliteAppDb db, Action<UserRole> onSignedIn)
    {
        _db = db;
        SignInCommand = new SimpleCommand(() =>
        {
            try
            {
                var (ok, role) = _db.Authenticate(Username.Trim(), Password);
                if (ok)
                {
                    Message = $"Signed in as {role}.";
                    onSignedIn(role);
                    RequestClose?.Invoke(true, role);
                    return;
                }

                _attemptsRemaining = Math.Max(0, _attemptsRemaining - 1);
                RaisePropertyChanged(nameof(AttemptsRemaining));
                Message = _attemptsRemaining > 0
                    ? "Invalid username/password."
                    : "Invalid username/password. Too many attempts.";

                if (_attemptsRemaining <= 0)
                {
                    RequestClose?.Invoke(false, null);
                }
            }
            catch (Exception ex)
            {
                Message = $"Login error: {ex.GetType().Name}: {ex.Message}";
            }
        });

        ExitCommand = new SimpleCommand(() => ConfirmDialogService.ConfirmExit(() => RequestClose?.Invoke(false, null)));
        ForgotPasswordCommand = new SimpleCommand(() => RequestForgotPassword?.Invoke());
    }

    public bool IsSignedIn { get; private set; }
    public int AttemptsRemaining => _attemptsRemaining;

    public event Action<bool, UserRole?>? RequestClose;
    public event Action? RequestForgotPassword;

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
    public SimpleCommand ExitCommand { get; }
    public SimpleCommand ForgotPasswordCommand { get; }

    public void MarkSignedIn()
    {
        IsSignedIn = true;
        RaisePropertyChanged(nameof(IsSignedIn));
    }
}
