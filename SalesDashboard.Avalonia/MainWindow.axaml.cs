using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SalesDashboard.Avalonia;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        WindowState = WindowState.Maximized;
    }

    private void OnBakeryWeeklyTabPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        vm.BakeryWeekTable.EnsureSummaryHidden();
    }

    private void OnCafeWeeklyTabPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        vm.CafeWeekTable.EnsureSummaryHidden();
    }

    private void OnCloseBakeryWeeklySummaryClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        vm.BakeryWeekTable.EnsureSummaryHidden();
    }

    private void OnCloseCafeWeeklySummaryClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;
        vm.CafeWeekTable.EnsureSummaryHidden();
    }
}
