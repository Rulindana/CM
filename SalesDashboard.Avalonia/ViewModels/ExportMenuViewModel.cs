using System.Collections.ObjectModel;
using System.Windows.Input;

namespace SalesDashboard.Avalonia;

public sealed record ExportMenuItem(string Title, ICommand Command);

public sealed class ExportMenuViewModel : NotifyBase
{
    private bool _isOpen;

    public ExportMenuViewModel()
    {
        Items = new ObservableCollection<ExportMenuItem>();
        CloseCommand = new SimpleCommand(() => IsOpen = false);
    }

    public ObservableCollection<ExportMenuItem> Items { get; }

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (_isOpen == value) return;
            _isOpen = value;
            RaisePropertyChanged();
        }
    }

    public SimpleCommand CloseCommand { get; }
}

