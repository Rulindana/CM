using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using System;

namespace SalesDashboard.Avalonia;

internal static class ConfirmDialogService
{
    // Non-blocking confirm dialog to avoid deadlocks on the UI thread.
    public static void ConfirmSave(Action onYes, string? message = null)
    {
        var msg = string.IsNullOrWhiteSpace(message) ? "Are you sure you want to save those data?" : message.Trim();

        try
        {
            Dispatcher.UIThread.Post(async () =>
            {
                var owner = GetMainWindow();
                var dialog = new ConfirmSaveDialog();
                if (dialog.DataContext is ConfirmSaveDialogViewModel vm)
                {
                    vm.Message = msg;
                }

                if (owner is null) return;

                var result = await dialog.ShowDialog<bool>(owner);
                if (result)
                {
                    onYes();
                }
            }, DispatcherPriority.Normal);
        }
        catch
        {
            // If dialog fails for any reason, don't block saving.
            onYes();
        }
    }

    private static global::Avalonia.Controls.Window? GetMainWindow()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            return desktop.MainWindow;
        }
        return null;
    }
}
