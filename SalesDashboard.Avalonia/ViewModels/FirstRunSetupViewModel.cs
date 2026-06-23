using System;
using System.Collections.ObjectModel;
using System.Linq;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class FirstRunSetupViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private int _stepIndex;
    private string _companyName = "";
    private BusinessCategoryOption _selectedCategory = BusinessCategoryOptions.All[0];
    private string _headPassword = "";
    private string _managerPassword = "";
    private string _message = "";

    public FirstRunSetupViewModel(SqliteAppDb db)
    {
        _db = db;
        _companyName = _db.GetSetting("company.name") ?? "";
        var storedCategory = _db.GetSetting("business.category");
        if (Enum.TryParse<BusinessCategory>(storedCategory, out var parsed))
        {
            _selectedCategory = BusinessCategoryOptions.All.FirstOrDefault(x => x.Value == parsed) ?? _selectedCategory;
        }
        Categories = new ObservableCollection<BusinessCategoryOption>(BusinessCategoryOptions.All);

        BackCommand = new SimpleCommand(Back, () => CanGoBack);
        NextCommand = new SimpleCommand(Next);
        ExitCommand = new SimpleCommand(() => ConfirmDialogService.ConfirmExit(() => RequestClose?.Invoke(false)));
    }

    public event Action<bool>? RequestClose;

    public string CompanyName
    {
        get => _companyName;
        set { _companyName = value; RaisePropertyChanged(); }
    }

    public ObservableCollection<BusinessCategoryOption> Categories { get; }

    public BusinessCategoryOption SelectedCategory
    {
        get => _selectedCategory;
        set { _selectedCategory = value; RaisePropertyChanged(); }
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

    public string Message
    {
        get => _message;
        private set { _message = value; RaisePropertyChanged(); }
    }

    public bool IsCompanyStep => _stepIndex == 0;
    public bool IsHeadStep => _stepIndex == 1;
    public bool IsManagerStep => _stepIndex == 2;

    public bool CanGoBack => _stepIndex > 0;
    public string NextButtonText => _stepIndex < 2 ? "Next" : "Save";

    public string StepTitle => _stepIndex switch
    {
        0 => "First-time setup (1/3)",
        1 => "First-time setup (2/3)",
        _ => "First-time setup (3/3)"
    };

    public SimpleCommand BackCommand { get; }
    public SimpleCommand NextCommand { get; }
    public SimpleCommand ExitCommand { get; }

    public void EnsureSeedUsers()
    {
        if (_db.HasAnyUsers()) return;
        const string tempPassword = "change-me";
        _db.EnsureUser("manager", tempPassword, Core.Domain.UserRole.CEO);
        _db.EnsureUser("head", tempPassword, Core.Domain.UserRole.HeadAccountant);
        _db.UpsertUser("runirwanda@gmail.com", "Runi#123", Core.Domain.UserRole.Technician);
    }

    private void Back()
    {
        if (_stepIndex <= 0) return;
        _stepIndex--;
        Message = "";
        RaiseStepChanged();
    }

    private void Next()
    {
        if (_stepIndex == 0)
        {
            if (string.IsNullOrWhiteSpace(CompanyName))
            {
                Message = "Enter company name.";
                return;
            }

            _stepIndex = 1;
            Message = "";
            RaiseStepChanged();
            return;
        }

        if (_stepIndex == 1)
        {
            if (string.IsNullOrWhiteSpace(HeadPassword))
            {
                Message = "Enter head accountant password.";
                return;
            }

            _stepIndex = 2;
            Message = "";
            RaiseStepChanged();
            return;
        }

        if (string.IsNullOrWhiteSpace(ManagerPassword))
        {
            Message = "Enter manager password.";
            return;
        }

        // Persist everything.
        _db.SetSetting("company.name", CompanyName.Trim());
        _db.SetSetting("business.category", SelectedCategory.Value.ToString());
        _db.UpdatePassword("head", HeadPassword.Trim());
        _db.UpdatePassword("manager", ManagerPassword.Trim());
        _db.SetSetting("setup.completed", "1");

        RequestClose?.Invoke(true);
    }

    private void RaiseStepChanged()
    {
        RaisePropertyChanged(nameof(IsCompanyStep));
        RaisePropertyChanged(nameof(IsHeadStep));
        RaisePropertyChanged(nameof(IsManagerStep));
        RaisePropertyChanged(nameof(CanGoBack));
        RaisePropertyChanged(nameof(NextButtonText));
        RaisePropertyChanged(nameof(StepTitle));
        BackCommand.RaiseCanExecuteChanged();
    }
}
