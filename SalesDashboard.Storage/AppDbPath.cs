using System.Runtime.InteropServices;
using SalesDashboard.Core;

namespace SalesDashboard.Storage;

public static class AppDbPath
{
    public static string GetDefaultDbPath()
    {
        var baseDir =
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
                : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        return Path.Combine(baseDir, AppConstants.AppName, "app.db");
    }
}

