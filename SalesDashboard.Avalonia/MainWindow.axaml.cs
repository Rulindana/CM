using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.Threading;
using Avalonia.Controls.Primitives;
using Avalonia;

namespace SalesDashboard.Avalonia;

public partial class MainWindow : Window
{
    private bool _closeConfirmed;
    private bool _tabStripHiderInstalled;

    public MainWindow()
    {
        InitializeComponent();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        WindowState = WindowState.Maximized;

        // Remove all TabControl header strips. Navigation is via the left sidebar.
        // TabStrips are created from templates, so hide them after layout too.
        InstallTabStripHider();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        if (_closeConfirmed) return;

        // Show a confirm-exit dialog. Cancel now; if user confirms we'll close again.
        e.Cancel = true;
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                var dialog = new ConfirmSaveDialog();
                if (dialog.DataContext is ConfirmSaveDialogViewModel vm)
                {
                    vm.HeaderText = "Exit";
                    vm.Message = "Are you sure you want to close LedgrFlow?";
                }

                var result = await dialog.ShowDialog<bool>(this);
                if (result)
                {
                    // Run auto-backup before closing if enabled.
                    if (DataContext is MainWindowViewModel mainVm)
                    {
                        try { mainVm.BackupSync.BackupIfEnabled(); }
                        catch { /* best-effort; don't block close */ }
                    }

                    _closeConfirmed = true;
                    Close();
                }
            }
            catch
            {
                // If dialog fails, keep app open.
            }
        }, DispatcherPriority.Normal);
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

    private void HideAllTabStrips()
    {
        try
        {
            foreach (var item in this.GetVisualDescendants().OfType<TabStripItem>())
            {
                item.IsVisible = false;
                item.IsHitTestVisible = false;
                item.Height = 0;
                item.MaxHeight = 0;
                item.Opacity = 0;
                item.Margin = new Thickness(0);
            }

            foreach (var strip in this.GetVisualDescendants().OfType<TabStrip>())
            {
                strip.IsVisible = false;
                strip.IsHitTestVisible = false;
                strip.Height = 0;
                strip.MaxHeight = 0;
                strip.Opacity = 0;
                strip.Margin = new Thickness(0);
            }
        }
        catch
        {
            // Best-effort: if template changes, the app should still run.
        }
    }

    private void InstallTabStripHider()
    {
        if (_tabStripHiderInstalled) return;
        _tabStripHiderInstalled = true;

        void Apply()
        {
            HideAllTabStrips();
        }

        // First pass, then after layout passes.
        Apply();
        Dispatcher.UIThread.Post(Apply, DispatcherPriority.Loaded);
        Dispatcher.UIThread.Post(Apply, DispatcherPriority.Background);

        // TabStrips can be (re)created later when the user navigates.
        // Keep enforcing invisibility on every layout update.
        LayoutUpdated += (_, _) => Apply();
    }

}
