using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;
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

    public static void ConfirmUnlockManager(SqliteAppDb db, Action onUnlocked)
    {
        try
        {
            Dispatcher.UIThread.Post(async () =>
            {
                var owner = GetMainWindow();
                if (owner is null) return;

                var dialog = new UnlockDialog();
                var result = await dialog.ShowDialog<bool>(owner);
                if (!result) return;

                if (dialog.DataContext is not UnlockDialogViewModel vm) return;
                var password = vm.Password ?? "";
                var (ok, role) = db.Authenticate("manager", password);
                if (!ok)
                {
                    // Backward compatibility: older installs used 'ceo' username.
                    (ok, role) = db.Authenticate("ceo", password);
                }

                if (ok && role == UserRole.CEO)
                {
                    onUnlocked();
                }
            }, DispatcherPriority.Normal);
        }
        catch
        {
            // If unlock dialog fails, do not unlock.
        }
    }

    public static void ShowInfo(string title, string message)
    {
        try
        {
            Dispatcher.UIThread.Post(async () =>
            {
                var owner = GetMainWindow();
                if (owner is null) return;

                var dialog = new InfoDialog();
                if (dialog.DataContext is InfoDialogViewModel vm)
                {
                    vm.TitleText = string.IsNullOrWhiteSpace(title) ? "Info" : title.Trim();
                    vm.Message = message ?? "";
                }

                await dialog.ShowDialog<bool>(owner);
            }, DispatcherPriority.Normal);
        }
        catch
        {
            // Ignore.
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
