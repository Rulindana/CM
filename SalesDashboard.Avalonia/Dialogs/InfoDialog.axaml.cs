using Avalonia.Controls;

namespace SalesDashboard.Avalonia;

public partial class InfoDialog : Window
{
    public InfoDialog()
    {
        InitializeComponent();
        DataContext = new InfoDialogViewModel(this);
    }
}

internal sealed class InfoDialogViewModel : NotifyBase
{
    private readonly Window _window;
    private string _titleText = "Info";
    private string _message = "";

    public InfoDialogViewModel(Window window)
    {
        _window = window;
        OkCommand = new SimpleCommand(() => _window.Close(true));
    }

    public string TitleText
    {
        get => _titleText;
        set { _titleText = value; RaisePropertyChanged(); }
    }

    public string Message
    {
        get => _message;
        set { _message = value; RaisePropertyChanged(); }
    }

    public SimpleCommand OkCommand { get; }
}

