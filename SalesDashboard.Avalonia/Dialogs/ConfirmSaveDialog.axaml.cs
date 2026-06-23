using Avalonia.Controls;
using System;

namespace SalesDashboard.Avalonia;

public partial class ConfirmSaveDialog : Window
{
    public ConfirmSaveDialog()
    {
        InitializeComponent();
        DataContext = new ConfirmSaveDialogViewModel(this);
    }
}

internal sealed class ConfirmSaveDialogViewModel : NotifyBase
{
    private readonly Window _window;
    private string _headerText = "Confirm";
    private string _message = "Are you sure you want to save those data?";

    public ConfirmSaveDialogViewModel(Window window)
    {
        _window = window;
        YesCommand = new SimpleCommand(() => _window.Close(true));
        CancelCommand = new SimpleCommand(() => _window.Close(false));
    }

    public string Message
    {
        get => _message;
        set { _message = value; RaisePropertyChanged(); }
    }

    public string HeaderText
    {
        get => _headerText;
        set { _headerText = value; RaisePropertyChanged(); }
    }

    public SimpleCommand YesCommand { get; }
    public SimpleCommand CancelCommand { get; }
}
