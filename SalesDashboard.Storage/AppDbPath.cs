using System.Runtime.InteropServices;
using SalesDashboard.Core;

namespace SalesDashboard.Storage;

public static class AppDbPath
{
    private static string GetBaseDirectory()
    {
        var baseDir =
            RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
                : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        return Path.Combine(baseDir, AppConstants.AppName);
    }

    public static string GetDefaultDbPath()
    {
        return Path.Combine(GetBaseDirectory(), "app.db");
    }

    public static string GetRegistryDbPath()
    {
        return Path.Combine(GetBaseDirectory(), "companies.db");
    }

    public static string GetCompaniesDirectory()
    {
        return Path.Combine(GetBaseDirectory(), "companies");
    }

    public static string GetCompanyDbPath(long companyId)
    {
        return Path.Combine(GetCompaniesDirectory(), $"company_{companyId}.db");
    }
}
