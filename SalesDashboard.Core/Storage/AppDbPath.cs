using System.Runtime.InteropServices;

namespace SalesDashboard.Core.Storage;

public static class AppDbPath
{
    public static string GetDefaultDbPath(string appName)
    {
        var baseDir =
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
                : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        return Path.Combine(baseDir, appName, "app.db");
    }
}

