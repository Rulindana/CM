using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Microsoft.Data.Sqlite;
using SalesDashboard.Storage;
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace SalesDashboard.Avalonia;

public sealed class BackupSyncViewModel : NotifyBase
{
    private const string BackupFolderSettingKey = "backup.folder";
    private const string AutoBackupSettingKey = "backup.auto";

    private readonly SqliteAppDb _db;
    private readonly string _dbPath;

    private string _status = "";
    private string _backupFolder = "";
    private bool _autoBackupEnabled;

    public BackupSyncViewModel(SqliteAppDb db, string dbPath)
    {
        _db = db;
        _dbPath = dbPath;

        BackupNowCommand = new SimpleCommand(BackupNow);
        RestoreLatestCommand = new SimpleCommand(RestoreLatest);
        EnableCloudBackupCommand = new SimpleCommand(EnableCloudBackup);
        DisableCloudBackupCommand = new SimpleCommand(DisableCloudBackup);
        ChooseBackupFolderCommand = new SimpleCommand(() => _ = ChooseBackupFolderAsync());

        LoadFromDbSettings();
        DetectCloudFolders();
    }

    public string Status
    {
        get => _status;
        private set { _status = value; RaisePropertyChanged(); }
    }

    public string BackupFolder
    {
        get => _backupFolder;
        private set { _backupFolder = value; RaisePropertyChanged(); }
    }

    public bool AutoBackupEnabled
    {
        get => _autoBackupEnabled;
        set
        {
            if (_autoBackupEnabled == value) return;
            _autoBackupEnabled = value;
            RaisePropertyChanged();
            _db.SetSetting(AutoBackupSettingKey, value ? "1" : "0");
        }
    }

    public string? DetectedGoogleDriveFolder { get; private set; }
    public string? DetectedDropboxFolder { get; private set; }

    public SimpleCommand BackupNowCommand { get; }
    public SimpleCommand RestoreLatestCommand { get; }
    public SimpleCommand EnableCloudBackupCommand { get; }
    public SimpleCommand DisableCloudBackupCommand { get; }
    public SimpleCommand ChooseBackupFolderCommand { get; }

    public void BackupIfEnabled()
    {
        if (!AutoBackupEnabled) return;
        BackupNow();
    }

    private void LoadFromDbSettings()
    {
        var folder = _db.GetSetting(BackupFolderSettingKey);
        BackupFolder = string.IsNullOrWhiteSpace(folder) ? "" : folder.Trim();

        var auto = _db.GetSetting(AutoBackupSettingKey);
        AutoBackupEnabled = string.Equals(auto?.Trim(), "1", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(auto?.Trim(), "true", StringComparison.OrdinalIgnoreCase);
    }

    private void DetectCloudFolders()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var userProfile = home;

        string? FirstExisting(params string[] candidates)
            => candidates.Select(p => ExpandHome(p, home)).FirstOrDefault(Directory.Exists);

        // Dropbox
        DetectedDropboxFolder = FirstExisting(
            Path.Combine(userProfile, "Dropbox"),
            Path.Combine(userProfile, "dropbox"),
            "~/Dropbox",
            "~/dropbox");

        // Google Drive (best-effort; users may have custom locations)
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            DetectedGoogleDriveFolder = FirstExisting(
                Path.Combine(userProfile, "Google Drive"),
                Path.Combine(userProfile, "GoogleDrive"),
                Path.Combine(userProfile, "My Drive"),
                Path.Combine(userProfile, "Google Drive", "My Drive"));
        }
        else
        {
            DetectedGoogleDriveFolder = FirstExisting(
                "~/Google Drive",
                "~/GoogleDrive",
                "~/google-drive",
                "~/Drive");
        }

        RaisePropertyChanged(nameof(DetectedGoogleDriveFolder));
        RaisePropertyChanged(nameof(DetectedDropboxFolder));
        EnableCloudBackupCommand.RaiseCanExecuteChanged();
    }

    private static string ExpandHome(string path, string home)
    {
        if (path.StartsWith("~/", StringComparison.Ordinal)) return Path.Combine(home, path.Substring(2));
        return path;
    }

    private static string GetDefaultBackupFolder()
    {
        var docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (string.IsNullOrWhiteSpace(docs))
        {
            docs = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        }
        return Path.Combine(docs, "LedgrFlow", "Backups");
    }

    private void SetBackupFolder(string folder)
    {
        BackupFolder = folder ?? "";
        _db.SetSetting(BackupFolderSettingKey, BackupFolder);
        Status = $"Backup folder set: {BackupFolder}";
    }

    private void EnableCloudBackup()
    {
        // Prefer Google Drive when both exist.
        var baseFolder = DetectedGoogleDriveFolder ?? DetectedDropboxFolder;
        if (string.IsNullOrWhiteSpace(baseFolder))
        {
            // Fall back to a stable local folder if cloud clients aren't installed.
            baseFolder = GetDefaultBackupFolder();
            SetBackupFolder(baseFolder);
            AutoBackupEnabled = true;
            Status = "Cloud folder not detected; using local backups folder instead.";
            return;
        }

        SetBackupFolder(Path.Combine(baseFolder, "LedgrFlowBackups"));
        AutoBackupEnabled = true;
        Status = DetectedGoogleDriveFolder is not null
            ? "Cloud backup enabled (Google Drive)."
            : "Cloud backup enabled (Dropbox).";
    }

    private void DisableCloudBackup()
    {
        AutoBackupEnabled = false;
        Status = "Auto-backup disabled.";
    }

    private async Task ChooseBackupFolderAsync()
    {
        try
        {
            var storageProvider = GetStorageProvider();
            if (storageProvider is null)
            {
                Status = "Cannot open folder picker (no main window).";
                return;
            }

            var result = await storageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "Choose backup folder",
                AllowMultiple = false,
            });

            var selected = result?.FirstOrDefault();
            var path = selected?.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path))
            {
                Status = "Backup folder selection cancelled.";
                return;
            }

            SetBackupFolder(path);
        }
        catch (Exception ex)
        {
            Status = $"Choose folder failed: {ex.Message}";
        }
    }

    private static IStorageProvider? GetStorageProvider()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return null;
        return desktop.MainWindow?.StorageProvider;
    }

    private void BackupNow()
    {
        try
        {
            var folder = string.IsNullOrWhiteSpace(BackupFolder) ? GetDefaultBackupFolder() : BackupFolder;
            Directory.CreateDirectory(folder);
            if (string.IsNullOrWhiteSpace(BackupFolder))
            {
                SetBackupFolder(folder);
            }

            CheckpointWal(_dbPath);

            var stamp = DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            var name = $"SalesDashboard-backup-{stamp}.db";
            var dest = Path.Combine(folder, name);
            File.Copy(_dbPath, dest, overwrite: true);
            Status = $"Backup created: {dest}";
        }
        catch (Exception ex)
        {
            Status = $"Backup failed: {ex.Message}";
        }
    }

    private void RestoreLatest()
    {
        try
        {
            var folder = string.IsNullOrWhiteSpace(BackupFolder) ? GetDefaultBackupFolder() : BackupFolder;
            if (!Directory.Exists(folder))
            {
                Status = "No backup folder found. Set a backup folder first.";
                return;
            }

            var latest = Directory.EnumerateFiles(folder, "*.db")
                .Select(p => new FileInfo(p))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .FirstOrDefault();

            if (latest is null)
            {
                Status = "No backups found in the backup folder.";
                return;
            }

            ConfirmDialogService.ConfirmSave(() =>
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
                    File.Copy(latest.FullName, _dbPath, overwrite: true);
                    Status = $"Restored backup: {latest.FullName}";
                    ConfirmDialogService.ShowInfo("Restore complete", "Backup restored. Please restart the app to load restored data.");
                }
                catch (Exception ex)
                {
                    Status = $"Restore failed: {ex.Message}";
                }
            }, "Restore latest backup? This will replace the local database. Restart is required.");
        }
        catch (Exception ex)
        {
            Status = $"Restore failed: {ex.Message}";
        }
    }

    private static void CheckpointWal(string dbPath)
    {
        try
        {
            var builder = new SqliteConnectionStringBuilder { DataSource = dbPath, Mode = SqliteOpenMode.ReadWrite };
            using var connection = new SqliteConnection(builder.ToString());
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "PRAGMA wal_checkpoint(FULL);";
            cmd.ExecuteNonQuery();
        }
        catch
        {
            // Best-effort; we'll still copy the db file.
        }
    }
}
