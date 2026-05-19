using Avalonia.Controls;

namespace SalesDashboard.Avalonia;

public partial class UnlockDialog : Window
{
    public UnlockDialog()
    {
        InitializeComponent();
        DataContext = new UnlockDialogViewModel(this);
    }
}

internal sealed class UnlockDialogViewModel : NotifyBase
{
    private readonly Window _window;
    private string _password = "";

    public UnlockDialogViewModel(Window window)
    {
        _window = window;
        UnlockCommand = new SimpleCommand(() => _window.Close(true));
        CancelCommand = new SimpleCommand(() => _window.Close(false));
    }

    public string Password
    {
        get => _password;
        set { _password = value; RaisePropertyChanged(); }
    }

    public SimpleCommand UnlockCommand { get; }
    public SimpleCommand CancelCommand { get; }
}

