using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace SalesDashboard.Avalonia;

internal static class AppLog
{
    private static readonly object Sync = new();

    public static string LogPath { get; } = GetLogPath();

    public static void Info(string message) => Write("INFO", message, null);
    public static void Error(string message, Exception ex) => Write("ERROR", message, ex);

    private static void Write(string level, string message, Exception? ex)
    {
        try
        {
            lock (Sync)
            {
                var dir = Path.GetDirectoryName(LogPath);
                if (!string.IsNullOrWhiteSpace(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                var sb = new StringBuilder();
                sb.Append(DateTimeOffset.Now.ToString("O"));
                sb.Append(" ");
                sb.Append(level);
                sb.Append(" ");
                sb.Append(message);
                sb.AppendLine();
                if (ex is not null)
                {
                    sb.AppendLine(ex.ToString());
                }

                File.AppendAllText(LogPath, sb.ToString());
            }
        }
        catch
        {
            // ignored
        }
    }

    private static string GetLogPath()
    {
        try
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                return Path.Combine(localAppData, "LedgrFlow", "app.log");
            }
        }
        catch
        {
            // ignored
        }

        try
        {
            return Path.Combine(AppContext.BaseDirectory, "app.log");
        }
        catch
        {
            return Path.Combine(Path.GetTempPath(), "LedgrFlow-app.log");
        }
    }
}
