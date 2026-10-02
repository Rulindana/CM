using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace SalesDashboard.Avalonia;

public sealed class SetupViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private string _companyName = "";
    private string _companyLogoPath = "";
    private BusinessCategoryOption _selectedCategory = BusinessCategoryOptions.All[0];
    private string _newDepartmentName = "";
    private string _headUsername = "";
    private string _managerUsername = "";
    private string _headPassword = "";
    private string _ceoPassword = "";
    private string _message = "";
    private bool _isLocked;

    public SetupViewModel(SqliteAppDb db)
    {
        _db = db;
        _companyName = _db.GetSetting("company.name") ?? "";
        _companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
        var storedCategory = _db.GetSetting("business.category");
        if (Enum.TryParse<BusinessCategory>(storedCategory, out var parsed))
        {
            _selectedCategory = BusinessCategoryOptions.All.FirstOrDefault(x => x.Value == parsed) ?? _selectedCategory;
        }
        Categories = new ObservableCollection<BusinessCategoryOption>(BusinessCategoryOptions.All);
        SaveCommand = new SimpleCommand(Save);
        CreateDepartmentCommand = new SimpleCommand(CreateDepartment);
        ChooseLogoCommand = new SimpleCommand(() => _ = ChooseLogoAsync());
        UnlockCommand = new SimpleCommand(Unlock, () => IsLocked);
        IsLocked = string.Equals(_db.GetSetting("setup.completed"), "1", StringComparison.OrdinalIgnoreCase);
    }

    public event Action? SetupChanged;

    public string CompanyName
    {
        get => _companyName;
        set { _companyName = value; RaisePropertyChanged(); }
    }

    public string CompanyLogoPath
    {
        get => _companyLogoPath;
        set { _companyLogoPath = value; RaisePropertyChanged(); }
    }

    public ObservableCollection<BusinessCategoryOption> Categories { get; }

    public BusinessCategoryOption SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            _selectedCategory = value;
            RaisePropertyChanged();
        }
    }

    public string NewDepartmentName
    {
        get => _newDepartmentName;
        set { _newDepartmentName = value; RaisePropertyChanged(); }
    }

    public string HeadPassword
    {
        get => _headPassword;
        set { _headPassword = value; RaisePropertyChanged(); }
    }

    public string HeadUsername
    {
        get => _headUsername;
        set { _headUsername = value; RaisePropertyChanged(); }
    }

    public string ManagerUsername
    {
        get => _managerUsername;
        set { _managerUsername = value; RaisePropertyChanged(); }
    }

    public string CeoPassword
    {
        get => _ceoPassword;
        set { _ceoPassword = value; RaisePropertyChanged(); }
    }

    public string Message
    {
        get => _message;
        private set { _message = value; RaisePropertyChanged(); }
    }

    public bool IsLocked
    {
        get => _isLocked;
        private set
        {
            _isLocked = value;
            RaisePropertyChanged();
            UnlockCommand.RaiseCanExecuteChanged();
        }
    }

    public SimpleCommand SaveCommand { get; }
    public SimpleCommand CreateDepartmentCommand { get; }
    public SimpleCommand ChooseLogoCommand { get; }
    public SimpleCommand UnlockCommand { get; }

    private void Save()
    {
        if (!string.IsNullOrWhiteSpace(CompanyName))
        {
            _db.SetSetting("company.name", CompanyName.Trim());
        }

        if (!string.IsNullOrWhiteSpace(CompanyLogoPath))
        {
            _db.SetSetting("company.logo.path", CompanyLogoPath.Trim());
        }
        else
        {
            _db.SetSetting("company.logo.path", "");
        }

        _db.SetSetting("business.category", SelectedCategory.Value.ToString());

        if (!string.IsNullOrWhiteSpace(HeadPassword))
        {
            _db.UpdatePasswordByRole(UserRole.HeadAccountant, HeadPassword.Trim());
        }

        if (!string.IsNullOrWhiteSpace(CeoPassword))
        {
            _db.UpdatePasswordByRole(UserRole.CEO, CeoPassword.Trim());
        }

        if (!string.IsNullOrWhiteSpace(HeadUsername))
        {
            _db.UpdateUsernameByRole(UserRole.HeadAccountant, HeadUsername.Trim());
        }

        if (!string.IsNullOrWhiteSpace(ManagerUsername))
        {
            _db.UpdateUsernameByRole(UserRole.CEO, ManagerUsername.Trim());
        }

        HeadUsername = "";
        ManagerUsername = "";
        HeadPassword = "";
        CeoPassword = "";
        Message = "Saved. If you changed passwords, use them on the Login tab.";
        IsLocked = true;
        SetupChanged?.Invoke();
    }

    private void Unlock()
    {
        ConfirmDialogService.ConfirmUnlockManager(_db, () =>
        {
            IsLocked = false;
            Message = "Editing unlocked.";
        });
    }

    private async Task ChooseLogoAsync()
    {
        try
        {
            var storageProvider = GetStorageProvider();
            if (storageProvider is null)
            {
                Message = "Cannot open file picker (no main window).";
                return;
            }

            var result = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Choose company logo",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Images")
                    {
                        Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.ico", "*.webp" }
                    }
                },
            });

            var file = result?.FirstOrDefault();
            var path = file?.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path))
            {
                Message = "Logo selection cancelled.";
                return;
            }

            CompanyLogoPath = path;
            _db.SetSetting("company.logo.path", path);
            Message = "Logo saved.";
            IsLocked = true;
            SetupChanged?.Invoke();
        }
        catch (Exception ex)
        {
            Message = $"Choose logo failed: {ex.Message}";
        }
    }

    private static IStorageProvider? GetStorageProvider()
    {
        if (global::Avalonia.Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop) return null;
        return desktop.MainWindow?.StorageProvider;
    }

    private void CreateDepartment()
    {
        var name = (NewDepartmentName ?? "").Trim();
        if (name.Length == 0)
        {
            Message = "Enter a department name.";
            return;
        }

        _db.SetSetting("business.category", SelectedCategory.Value.ToString());
        var id = _db.InsertDepartment(name);
        if (SelectedCategory.Value == BusinessCategory.RestaurantCoffee)
        {
            _db.UpsertDepartmentShiftDef(id, 0, "AM", enabled: true);
            _db.UpsertDepartmentShiftDef(id, 1, "PM", enabled: true);
        }
        else
        {
            _db.UpsertDepartmentShiftDef(id, 0, "Full Day", enabled: true);
            _db.UpsertDepartmentShiftDef(id, 1, "PM", enabled: false);
        }
        NewDepartmentName = "";
        Message = "Department created.";
        IsLocked = true;
        SetupChanged?.Invoke();
    }
}
