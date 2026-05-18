using Avalonia;
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace SalesDashboard.Avalonia;

internal static class Program
{
    public static void Main(string[] args)
    {
        var crashLogPath = GetCrashLogPath();
        InstallGlobalExceptionHandlers(crashLogPath);
        AppLog.Info("Starting LedgrFlow");

        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            TryAppendCrashLog(crashLogPath, "FATAL", ex);
            AppLog.Error("Fatal crash in Program.Main", ex);
            throw;
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();

    private static string GetCrashLogPath()
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(localAppData, "LedgrFlow", "crash.log");
            }
        }
        catch
        {
            // ignored
        }

        return Path.Combine(AppContext.BaseDirectory, "crash.log");
    }

    private static void InstallGlobalExceptionHandlers(string crashLogPath)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                TryAppendCrashLog(crashLogPath, "UnhandledException", ex);
            }
            else
            {
                TryAppendCrashLog(crashLogPath, "UnhandledException", new Exception($"Non-exception: {e.ExceptionObject}"));
            }
        };

        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            TryAppendCrashLog(crashLogPath, "UnobservedTaskException", e.Exception);
        };
    }

    private static void TryAppendCrashLog(string crashLogPath, string kind, Exception ex)
    {
        try
        {
            var dir = Path.GetDirectoryName(crashLogPath);
            if (!string.IsNullOrWhiteSpace(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var sb = new StringBuilder();
            sb.AppendLine("========================================");
            sb.AppendLine(DateTimeOffset.Now.ToString("O"));
            sb.AppendLine(kind);
            sb.AppendLine($"Process: {Process.GetCurrentProcess().ProcessName} ({Environment.ProcessId})");
            sb.AppendLine($"OS: {RuntimeInformation.OSDescription}");
            sb.AppendLine($".NET: {RuntimeInformation.FrameworkDescription}");
            sb.AppendLine(ex.ToString());
            File.AppendAllText(crashLogPath, sb.ToString());
        }
        catch
        {
            // ignored
        }
    }
}
