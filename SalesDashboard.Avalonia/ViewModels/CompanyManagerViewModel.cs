using System.Collections.ObjectModel;
using System.Linq;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class CompanyManagerViewModel : NotifyBase
{
    private readonly CompanyRegistryDb _registry;
    private readonly string _currentDbPath;
    private string _newCompanyName = "";
    private string _headPassword = "";
    private string _managerPassword = "";
    private BusinessCategoryOption _selectedCategory = BusinessCategoryOptions.All[0];
    private CompanyRegistryDb.CompanyRow? _selectedCompany;
    private string _message = "";
    private bool _editingUnlocked;

    public CompanyManagerViewModel(CompanyRegistryDb registry, string currentDbPath)
    {
        _registry = registry;
        _currentDbPath = currentDbPath;
        Companies = new ObservableCollection<CompanyRegistryDb.CompanyRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        CreateCompanyCommand = new SimpleCommand(CreateCompany);
        SaveChangesCommand = new SimpleCommand(SaveChanges, () => !IsLocked);
        UnlockCommand = new SimpleCommand(Unlock, () => IsLocked);
        SwitchCompanyCommand = new SimpleCommand(SwitchCompany, () => SelectedCompany is not null);
        Refresh();
    }

    public event Action<string>? CompanySwitchRequested;

    public ObservableCollection<CompanyRegistryDb.CompanyRow> Companies { get; }

    public string CurrentCompanyText
    {
        get
        {
            var current = Companies.FirstOrDefault(x => string.Equals(x.DbPath, _currentDbPath, StringComparison.OrdinalIgnoreCase))
                          ?? _registry.GetActiveCompany();
            return current is null
                ? "Current company: none"
                : $"Current company: {current.Name} ({GetCategoryDisplayName(current.Category)})";
        }
    }

    public CompanyRegistryDb.CompanyRow? SelectedCompany
    {
        get => _selectedCompany;
        set
        {
            _selectedCompany = value;
            RaisePropertyChanged();
            SwitchCompanyCommand.RaiseCanExecuteChanged();
        }
    }

    public string NewCompanyName
    {
        get => _newCompanyName;
        set { _newCompanyName = value; RaisePropertyChanged(); }
    }

    public string HeadPassword
    {
        get => _headPassword;
        set { _headPassword = value; RaisePropertyChanged(); }
    }

    public string ManagerPassword
    {
        get => _managerPassword;
        set { _managerPassword = value; RaisePropertyChanged(); }
    }

    public ObservableCollection<BusinessCategoryOption> Categories { get; } = new(BusinessCategoryOptions.All);

    public BusinessCategoryOption SelectedCategory
    {
        get => _selectedCategory;
        set { _selectedCategory = value; RaisePropertyChanged(); }
    }

    public string Message
    {
        get => _message;
        private set { _message = value; RaisePropertyChanged(); }
    }

    public bool IsLocked => Companies.Count > 0 && !_editingUnlocked;

    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand CreateCompanyCommand { get; }
    public SimpleCommand SaveChangesCommand { get; }
    public SimpleCommand UnlockCommand { get; }
    public SimpleCommand SwitchCompanyCommand { get; }

    public void Refresh()
    {
        Companies.Clear();
        foreach (var company in _registry.ListCompanies())
        {
            Companies.Add(company);
        }

        var active = _registry.GetActiveCompany();
        if (active is not null)
        {
            SelectedCompany = Companies.FirstOrDefault(x => x.Id == active.Id) ?? Companies.FirstOrDefault();
        }
        else if (SelectedCompany is not null && Companies.All(x => x.Id != SelectedCompany.Id))
        {
            SelectedCompany = Companies.FirstOrDefault();
        }

        Message = "";
        RaisePropertyChanged(nameof(CurrentCompanyText));
        RaisePropertyChanged(nameof(IsLocked));
        SaveChangesCommand.RaiseCanExecuteChanged();
        UnlockCommand.RaiseCanExecuteChanged();
        SwitchCompanyCommand.RaiseCanExecuteChanged();
    }

    public void SyncCurrentCompanyFromDb(string companyName, BusinessCategory category)
    {
        var active = _registry.GetActiveCompany();
        if (active is null) return;
        _registry.UpdateCompany(active.Id, companyName, category.ToString(), active.DbPath, active.Active);
        RaisePropertyChanged(nameof(CurrentCompanyText));
        Refresh();
    }

    private void CreateCompany()
    {
        if (IsLocked)
        {
            Message = "Unlock to create or edit companies.";
            return;
        }

        var name = (NewCompanyName ?? "").Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            Message = "Enter a company name.";
            return;
        }

        var headPassword = (HeadPassword ?? "").Trim();
        var managerPassword = (ManagerPassword ?? "").Trim();
        if (headPassword.Length == 0 || managerPassword.Length == 0)
        {
            Message = "Enter both passwords.";
            return;
        }

        var category = SelectedCategory.Value;
        var row = _registry.InsertCompany(name, category.ToString(), "", active: false);
        var dbPath = AppDbPath.GetCompanyDbPath(row.Id);
        _registry.UpdateCompany(row.Id, name, category.ToString(), dbPath, active: false);

        var db = new SqliteAppDb(dbPath);
        db.Initialize();
        db.SetSetting("company.name", name);
        db.SetSetting("business.category", category.ToString());
        db.SetSetting("setup.completed", "1");
        db.EnsureUser("head", headPassword, UserRole.HeadAccountant);
        db.EnsureUser("manager", managerPassword, UserRole.CEO);

        NewCompanyName = "";
        HeadPassword = "";
        ManagerPassword = "";
        Message = "Company created.";

        _registry.SetActiveCompany(row.Id);
        _editingUnlocked = false;
        Refresh();
        CompanySwitchRequested?.Invoke(dbPath);
    }

    private void SaveChanges()
    {
        foreach (var company in Companies)
        {
            var name = (company.Name ?? "").Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                Message = $"Company {company.Id} needs a name.";
                return;
            }

            var category = (company.Category ?? "").Trim();
            if (string.IsNullOrWhiteSpace(category))
            {
                Message = $"Company {company.Id} needs a category.";
                return;
            }

            _registry.UpdateCompany(company.Id, name, category, company.DbPath, company.Active);

            if (!string.IsNullOrWhiteSpace(company.DbPath))
            {
                var db = new SqliteAppDb(company.DbPath);
                db.Initialize();
                db.SetSetting("company.name", name);
                db.SetSetting("business.category", category);
            }
        }

        Message = "Company changes saved.";
        Refresh();
        Message = "Company changes saved.";
        _editingUnlocked = false;
        SaveChangesCommand.RaiseCanExecuteChanged();
        UnlockCommand.RaiseCanExecuteChanged();
    }

    private static string GetCategoryDisplayName(string categoryCode)
    {
        var parsed = Enum.TryParse<BusinessCategory>(categoryCode, ignoreCase: true, out var category)
            ? category
            : BusinessCategory.RestaurantCoffee;
        return BusinessCategoryOptions.All.FirstOrDefault(x => x.Value == parsed)?.DisplayName ?? categoryCode;
    }

    private void Unlock()
    {
        ConfirmDialogService.ConfirmUnlockManager(new SqliteAppDb(_currentDbPath), () =>
        {
            _editingUnlocked = true;
            Message = "Editing unlocked.";
            RaisePropertyChanged(nameof(IsLocked));
            SaveChangesCommand.RaiseCanExecuteChanged();
            UnlockCommand.RaiseCanExecuteChanged();
        });
    }

    private void SwitchCompany()
    {
        if (SelectedCompany is null) return;
        ConfirmDialogService.ConfirmSwitchCompany(SelectedCompany.Name, () =>
        {
            _registry.SetActiveCompany(SelectedCompany.Id);
            Message = $"Switched to {SelectedCompany.Name}.";
            RaisePropertyChanged(nameof(CurrentCompanyText));
            CompanySwitchRequested?.Invoke(SelectedCompany.DbPath);
        });
    }
}
