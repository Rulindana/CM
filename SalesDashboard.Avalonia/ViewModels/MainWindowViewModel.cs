using SalesDashboard.Core;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace SalesDashboard.Avalonia;

public sealed class MainWindowViewModel : NotifyBase
{
    public string UiBuildId { get; } = "UI-2026-05-16-01";
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private readonly string _dbPath;
    private string _statusText = "Offline-first (local SQLite).";
    private bool _isSignedIn;
    private UserRole? _role;
    private ModuleKind _selectedModule;
    private int _selectedMainTabIndex;
    private readonly ObservableCollection<DepartmentConfigRow> _extraDepartments = new();
    private bool _isCustomDepartmentLocked;
    private long _bakeryDepartmentId;
    private long _cafeDepartmentId;
    private long _activeDepartmentId;
    private string _activeDepartmentName = "";
    private string _shift0Name = "AM";
    private string _shift1Name = "PM";
    private bool _hasSecondShift = true;
    private int _selectedBakeryReportsTabIndex;
    private int _selectedCafeReportsTabIndex;
    private int _selectedBakeryModuleTabIndex;
    private int _selectedCafeModuleTabIndex;
    private int _selectedCustomModuleTabIndex;
    private bool _canEnterDashboard;

    public MainWindowViewModel()
    {
        _dbPath = AppDbPath.GetDefaultDbPath();
        _db = new SqliteAppDb(_dbPath);
        _db.Initialize();
        _adjustments = new ReportAdjustmentsDb(_dbPath);
        _adjustments.Initialize();

        StatusText = "";

        LoadFixedDepartmentIds();

        if (!_db.HasAnyUsers())
        {
            const string tempPassword = "change-me";
            _db.EnsureUser("manager", tempPassword, UserRole.CEO);
            _db.EnsureUser("head", tempPassword, UserRole.HeadAccountant);
            StatusText = "";
        }

        Bakery = new BakeryAmPmViewModel(_db);
        Bakery.CanEdit = false;
        Cafe = new CafeAmPmViewModel(_db);
        Cafe.CanEdit = false;
        Inhouses = new InhousesViewModel(_db);
        Inhouses.CanEdit = false;
        Extra = new ExtraViewModel(_db);
        Extra.CanEdit = false;
        BakeryDaily = new DailyDetailViewModel(_db, Department.Bakery);
        CafeDaily = new DailyDetailViewModel(_db, Department.Cafe);
        BakeryDailyTable = new BakeryDailyTableViewModel(_db);
        CafeDailyTable = new CafeDailyTableViewModel(_db);

        Bakery.DaySaved += d =>
        {
            BakeryDailyTable.Date = d;
            BakeryDailyTable.Refresh();
        };
        Cafe.DaySaved += d =>
        {
            CafeDaily.Date = d;
            CafeDailyTable.Date = d;
            CafeDailyTable.Refresh();
        };

        BakeryWeekly = new PeriodSummaryViewModel(_db, Department.Bakery);
        BakeryMonthly = new PeriodSummaryViewModel(_db, Department.Bakery);
        BakeryYearly = new PeriodSummaryViewModel(_db, Department.Bakery);
        BakeryWeekTable = new BakeryWeeklyTableViewModel(_db, _adjustments);
        BakeryMonthTable = new BakeryMonthlyTableViewModel(_db);
        BakeryWeekBlocks = new BakeryWeekBlocksViewModel(_db, _adjustments);
        BakeryMonthReport = new BakeryMonthReportViewModel(_db, _adjustments);
        BakeryYearReport = new BakeryYearReportViewModel(_db, _adjustments);
        BakeryYearTable = new BakeryYearTableViewModel(_db, _adjustments);
        BakeryIncomeExpensesSheet = new BakeryIncomeExpensesSheetViewModel(_db, _adjustments);

        CafeWeekly = new PeriodSummaryViewModel(_db, Department.Cafe);
        CafeMonthly = new PeriodSummaryViewModel(_db, Department.Cafe);
        CafeYearly = new PeriodSummaryViewModel(_db, Department.Cafe);
        CafeWeekTable = new CafeWeeklyTableViewModel(_db, _adjustments);
        CafeMonthTable = new CafeMonthlyTableViewModel(_db);
        CafeWeekBlocks = new CafeWeekBlocksViewModel(_db, _adjustments);
        CafeMonthReport = new CafeMonthReportViewModel(_db, _adjustments);
        CafeYearReport = new CafeYearReportViewModel(_db, _adjustments);
        CafeYearTable = new CafeYearTableViewModel(_db, _adjustments);

        SelectBakeryCommand = new SimpleCommand(() =>
        {
            SetActiveDepartment(_bakeryDepartmentId, "Bakery");
            SelectedModule = ModuleKind.Bakery;
        }, () => IsSignedIn);
        SelectCafeCommand = new SimpleCommand(() =>
        {
            SetActiveDepartment(_cafeDepartmentId, "Cafe");
            // Use the unified Bakery-style module for Cafe as well, so each department is isolated by department_id
            // (and we avoid mixing legacy fixed-department tables).
            SelectedModule = ModuleKind.Bakery;
            SelectedBakeryModuleTabIndex = 0;
        }, () => IsSignedIn);
        SelectInhousesCommand = new SimpleCommand(() => SelectedModule = ModuleKind.Inhouses, () => IsSignedIn);
        SelectExtraCommand = new SimpleCommand(() => SelectedModule = ModuleKind.Extra, () => IsSignedIn);
        // Extra departments reuse the Bakery-style UI (unified department_id-backed tables).
        SelectCustomCommand = new SimpleCommand(() => SelectedModule = ModuleKind.Bakery, () => IsSignedIn);
        BackCommand = new SimpleCommand(() => SelectedModule = ModuleKind.None, () => IsSignedIn && SelectedModule != ModuleKind.None);
        GoLoginCommand = new SimpleCommand(() => SelectedMainTabIndex = 0);
        GoSetupCommand = new SimpleCommand(() => SelectedMainTabIndex = 1);
        GoConfigCommand = new SimpleCommand(() => SelectedMainTabIndex = 2);
        GoDashboardCommand = new SimpleCommand(() => SelectedMainTabIndex = 3, () => CanEnterDashboard);
        SetBakeryModuleTabCommand = new ParamCommand(p => SelectedBakeryModuleTabIndex = CoerceTabIndex(p));
        SetCafeModuleTabCommand = new ParamCommand(p => SelectedCafeModuleTabIndex = CoerceTabIndex(p));
        SetCustomModuleTabCommand = new ParamCommand(p => SelectedCustomModuleTabIndex = CoerceTabIndex(p));
        RefreshBakeryDailyCommand = new SimpleCommand(() =>
        {
            BakeryDailyTable.Refresh();
        });
        RefreshCafeDailyCommand = new SimpleCommand(() =>
        {
            CafeDaily.Refresh();
            CafeDailyTable.Date = CafeDaily.Date;
            CafeDailyTable.Refresh();
        });
        SaveBakeryDailyExtrasCommand = new SimpleCommand(() =>
        {
            ConfirmDialogService.ConfirmSave(() =>
            {
                BakeryDailyTable.SaveAdjustmentsCommand.Execute(null);
                BakeryDailyTable.RefreshTableOnly();
            });
        });
        SaveCafeDailyExtrasCommand = new SimpleCommand(() =>
        {
            ConfirmDialogService.ConfirmSave(() =>
            {
                CafeDailyTable.SaveAdjustmentsCommand.Execute(null);
                CafeDailyTable.RefreshTableOnly();
            });
        });

        LoginViewModel? loginVm = null;
        loginVm = new LoginViewModel(_db, role =>
        {
            ForceSignIn(role);
            loginVm!.MarkSignedIn();
        });
        Login = loginVm;

        Progress = new ProgressViewModel(_db, _adjustments);
        Config = new DepartmentConfigViewModel(_db);
        Setup = new SetupViewModel(_db);
	        Setup.SetupChanged += () =>
	        {
	            Config.RefreshCommand.Execute(null);
	            Progress.RefreshDepartments();
	            RefreshExtraDepartments();
	            RefreshSetupState();
	        };
			        Suppliers = new SuppliersViewModel(_db);
			        Banks = new BanksViewModel(_db);
			        Banks.BanksChanged += RefreshBankDependentViews;
		        ExportMenu = new ExportMenuViewModel();
		        ShowExportMenuCommand = new SimpleCommand(ShowExportMenu, () => IsSignedIn && _activeDepartmentId != 0);
			        InhouseContacts = new InhouseContactsViewModel(_db);
		        Custom = new DynamicDepartmentEntryViewModel(_db, Config);
        SelectDepartmentCommand = new ParamCommand(p =>
        {
            if (p is not DepartmentConfigRow dept) return;
            ActiveDepartmentName = dept.Name;
            IsCustomDepartmentLocked = false;
            SetActiveDepartment(dept.Id, dept.Name);
            // Use the Bakery module UI for any selected department.
            SelectedModule = ModuleKind.Bakery;
            SelectedBakeryModuleTabIndex = 0;
            SelectedMainTabIndex = 3;
            StatusText = "";
        }, p => IsSignedIn && p is DepartmentConfigRow d && d.Active);
	        Config.ConfigurationChanged += RefreshExtraDepartments;
	        Config.ConfigurationChanged += () => Progress.RefreshDepartments();
	        Config.ConfigurationChanged += RefreshSetupState;
	        Config.ConfigurationChanged += RefreshActiveShiftDefs;
        RefreshExtraDepartments();
        Progress.RefreshDepartments();
        RefreshSetupState();
        CustomDaily = new CustomDailyReportViewModel(_db);
        CustomPeriod = new CustomPeriodTableViewModel(_db);
        CustomYear = new CustomYearTableViewModel(_db);
        CustomProgress = new CustomProgressViewModel(_db);

        Custom.SelectedDepartmentChanged += dept =>
        {
            CustomDaily.Department = dept;
            CustomPeriod.Department = dept;
            CustomYear.Department = dept;
            CustomProgress.Department = dept;
            RaisePropertyChanged(nameof(CustomSelectedDepartmentName));
        };
    }

    public void ForceSignIn(UserRole role)
    {
        _role = role;
        IsSignedIn = true;
        StatusText = "";
        var canEnterData = role is UserRole.HeadAccountant or UserRole.CEO;
        Bakery.CanEdit = canEnterData;
        Cafe.CanEdit = canEnterData;
        Inhouses.CanEdit = canEnterData;
        Extra.CanEdit = canEnterData;
        SelectedModule = ModuleKind.None;
        RefreshSetupState();
        SelectedMainTabIndex = CanEnterDashboard ? 3 : 2;
        SelectBakeryCommand.RaiseCanExecuteChanged();
        SelectCafeCommand.RaiseCanExecuteChanged();
        SelectInhousesCommand.RaiseCanExecuteChanged();
        SelectExtraCommand.RaiseCanExecuteChanged();
        SelectCustomCommand.RaiseCanExecuteChanged();
        BackCommand.RaiseCanExecuteChanged();
        GoDashboardCommand.RaiseCanExecuteChanged();
        RaisePropertyChanged(nameof(CanAccessBakery));
        RaisePropertyChanged(nameof(CanAccessCafe));
        RaisePropertyChanged(nameof(CanAccessInhouses));
        RaisePropertyChanged(nameof(CanAccessExtra));
    }

    public string StatusText
    {
        get => _statusText;
        private set { _statusText = value; RaisePropertyChanged(); }
    }

    public bool IsSignedIn
    {
        get => _isSignedIn;
        private set { _isSignedIn = value; RaisePropertyChanged(); }
    }

    public bool CanAccessBakery => IsSignedIn;
    public bool CanAccessCafe => IsSignedIn;
    public bool CanAccessInhouses => IsSignedIn;
    public bool CanAccessExtra => IsSignedIn;

    public int SelectedMainTabIndex
    {
        get => _selectedMainTabIndex;
        set
        {
            var next = value;
            if (!IsSignedIn && next != 0)
            {
                next = 0;
            }

            if (_selectedMainTabIndex == next) return;
            _selectedMainTabIndex = next;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(IsOnDashboardTab));
        }
    }

    public bool IsOnDashboardTab => SelectedMainTabIndex == 3;

    public bool CanEnterDashboard
    {
        get => _canEnterDashboard;
        private set
        {
            if (_canEnterDashboard == value) return;
            _canEnterDashboard = value;
            RaisePropertyChanged();
            GoDashboardCommand.RaiseCanExecuteChanged();
        }
    }

    public int SelectedBakeryModuleTabIndex
    {
        get => _selectedBakeryModuleTabIndex;
        set
        {
            if (_selectedBakeryModuleTabIndex == value) return;
            _selectedBakeryModuleTabIndex = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(ShowBakeryDataEntryPane));
            RaisePropertyChanged(nameof(ShowBakeryReportsPane));

            // Auto-refresh when switching between Data Entry / Reports.
            if (ShowBakeryDataEntryPane)
            {
                Bakery.RefreshDayCommand.Execute(null);
            }
            else if (ShowBakeryReportsPane)
            {
                RefreshBakeryReportsTab(_selectedBakeryReportsTabIndex);
            }
        }
    }

    public int SelectedCafeModuleTabIndex
    {
        get => _selectedCafeModuleTabIndex;
        set
        {
            if (_selectedCafeModuleTabIndex == value) return;
            _selectedCafeModuleTabIndex = value;
            RaisePropertyChanged();
        }
    }

    public int SelectedCustomModuleTabIndex
    {
        get => _selectedCustomModuleTabIndex;
        set
        {
            if (_selectedCustomModuleTabIndex == value) return;
            _selectedCustomModuleTabIndex = value;
            RaisePropertyChanged();
        }
    }

    public int SelectedBakeryReportsTabIndex
    {
        get => _selectedBakeryReportsTabIndex;
        set
        {
            if (_selectedBakeryReportsTabIndex == value) return;
            _selectedBakeryReportsTabIndex = value;
            RaisePropertyChanged();

            // When entering Weekly, default to the table view.
            if (value == 1)
            {
                BakeryWeekTable.IsSummaryVisible = false;
            }

            // Auto-refresh for the selected tab.
            RefreshBakeryReportsTab(value);
        }
    }

    public int SelectedCafeReportsTabIndex
    {
        get => _selectedCafeReportsTabIndex;
        set
        {
            if (_selectedCafeReportsTabIndex == value) return;
            _selectedCafeReportsTabIndex = value;
            RaisePropertyChanged();

            // When entering Weekly, default to the table view.
            if (value == 1)
            {
                CafeWeekTable.IsSummaryVisible = false;
            }
        }
    }

	    private void RefreshBakeryReportsTab(int tabIndex)
	    {
	        switch (tabIndex)
	        {
            case 0: // Daily
                BakeryDailyTable.Refresh();
                break;
            case 1: // Weekly
                BakeryWeekTable.RefreshCommand.Execute(null);
                break;
            case 2: // Monthly
                BakeryMonthTable.RefreshCommand.Execute(null);
                BakeryMonthReport.RefreshCommand.Execute(null);
                break;
            case 3: // Year
                BakeryYearTable.RefreshCommand.Execute(null);
                BakeryYearReport.RefreshCommand.Execute(null);
                break;
            case 4: // Income & Expenses
                BakeryIncomeExpensesSheet.RefreshCommand.Execute(null);
                break;
            case 5: // Suppliers
                Suppliers.RefreshCommand.Execute(null);
                break;
            case 6: // Banks
                Banks.RefreshCommand.Execute(null);
                break;
            case 7: // Inhouse
                InhouseContacts.RefreshCommand.Execute(null);
                break;
	        }
	    }

	    private void RefreshBankDependentViews()
	    {
	        if (_activeDepartmentId == 0) return;
	        try
	        {
	            BakeryDailyTable.RefreshTableOnly();
	            BakeryWeekTable.Refresh();
	        }
	        catch
	        {
	        }
	    }

    public ModuleKind SelectedModule
    {
        get => _selectedModule;
        set
        {
            _selectedModule = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(ShowHome));
            RaisePropertyChanged(nameof(ShowBakery));
            RaisePropertyChanged(nameof(ShowCafe));
            RaisePropertyChanged(nameof(ShowInhouses));
            RaisePropertyChanged(nameof(ShowExtra));
            RaisePropertyChanged(nameof(ShowCustom));
            RaisePropertyChanged(nameof(ShowBakeryDataEntryPane));
            RaisePropertyChanged(nameof(ShowBakeryReportsPane));
            BackCommand.RaiseCanExecuteChanged();
        }
    }

    public bool ShowHome => SelectedModule == ModuleKind.None;
    public bool ShowBakery => SelectedModule == ModuleKind.Bakery;
    public bool ShowCafe => SelectedModule == ModuleKind.Cafe;
    public bool ShowInhouses => SelectedModule == ModuleKind.Inhouses;
    public bool ShowExtra => SelectedModule == ModuleKind.Extra;
    public bool ShowCustom => false;

    public bool ShowBakeryDataEntryPane => ShowBakery && SelectedBakeryModuleTabIndex == 0;
    public bool ShowBakeryReportsPane => ShowBakery && SelectedBakeryModuleTabIndex == 1;

    public ObservableCollection<DepartmentConfigRow> ExtraDepartments => _extraDepartments;
    public bool IsCustomDepartmentLocked
    {
        get => _isCustomDepartmentLocked;
        set { _isCustomDepartmentLocked = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(ShowCustomDepartmentPicker)); }
    }

    public bool ShowCustomDepartmentPicker => !IsCustomDepartmentLocked;
    public string CustomSelectedDepartmentName => Custom.SelectedDepartment?.Name ?? "";

    public LoginViewModel Login { get; }
    public SetupViewModel Setup { get; }
    public ProgressViewModel Progress { get; }
	    public DepartmentConfigViewModel Config { get; }
	    public SuppliersViewModel Suppliers { get; }
	    public BanksViewModel Banks { get; }
	    public InhouseContactsViewModel InhouseContacts { get; }
	    public DynamicDepartmentEntryViewModel Custom { get; }
    public CustomDailyReportViewModel CustomDaily { get; }
    public CustomPeriodTableViewModel CustomPeriod { get; }
    public CustomYearTableViewModel CustomYear { get; }
    public CustomProgressViewModel CustomProgress { get; }
    public BakeryAmPmViewModel Bakery { get; }
    public CafeAmPmViewModel Cafe { get; }
    public InhousesViewModel Inhouses { get; }
    public ExtraViewModel Extra { get; }

    public DateTimeOffset BakeryReportDate
    {
        get => BakeryDaily.Date;
        set
        {
            BakeryDailyTable.Date = value;
            BakeryDailyTable.Refresh();
            BakeryIncomeExpensesSheet.Date = value;
            RaisePropertyChanged();
        }
    }

    public string ActiveDepartmentName
    {
        get => _activeDepartmentName;
        private set { _activeDepartmentName = value; RaisePropertyChanged(); }
    }

    public string Shift0Name
    {
        get => _shift0Name;
        private set { _shift0Name = value; RaisePropertyChanged(); }
    }

    public string Shift1Name
    {
        get => _shift1Name;
        private set { _shift1Name = value; RaisePropertyChanged(); }
    }

    public bool HasSecondShift
    {
        get => _hasSecondShift;
        private set { _hasSecondShift = value; RaisePropertyChanged(); }
    }

    public DateTimeOffset CafeReportDate
    {
        get => CafeDaily.Date;
        set
        {
            CafeDaily.Date = value;
            CafeDailyTable.Date = value;
            CafeDailyTable.Refresh();
            RaisePropertyChanged();
        }
    }

    public SimpleCommand GoLoginCommand { get; }
	    public SimpleCommand GoSetupCommand { get; }
	    public SimpleCommand GoConfigCommand { get; }
	    public SimpleCommand GoDashboardCommand { get; }
	    public ExportMenuViewModel ExportMenu { get; }
	    public SimpleCommand ShowExportMenuCommand { get; }
    public ParamCommand SetBakeryModuleTabCommand { get; }
    public ParamCommand SetCafeModuleTabCommand { get; }
    public ParamCommand SetCustomModuleTabCommand { get; }
    public DailyDetailViewModel BakeryDaily { get; }
    public BakeryDailyTableViewModel BakeryDailyTable { get; }
    public PeriodSummaryViewModel BakeryWeekly { get; }
    public PeriodSummaryViewModel BakeryMonthly { get; }
    public PeriodSummaryViewModel BakeryYearly { get; }
    public BakeryWeeklyTableViewModel BakeryWeekTable { get; }
    public BakeryMonthlyTableViewModel BakeryMonthTable { get; }
    public BakeryWeekBlocksViewModel BakeryWeekBlocks { get; }
    public BakeryMonthReportViewModel BakeryMonthReport { get; }
    public BakeryYearReportViewModel BakeryYearReport { get; }
    public BakeryYearTableViewModel BakeryYearTable { get; }
    public BakeryIncomeExpensesSheetViewModel BakeryIncomeExpensesSheet { get; }

    public DailyDetailViewModel CafeDaily { get; }
    public CafeDailyTableViewModel CafeDailyTable { get; }
    public PeriodSummaryViewModel CafeWeekly { get; }
    public PeriodSummaryViewModel CafeMonthly { get; }
    public PeriodSummaryViewModel CafeYearly { get; }
    public CafeWeeklyTableViewModel CafeWeekTable { get; }
    public CafeMonthlyTableViewModel CafeMonthTable { get; }
    public CafeWeekBlocksViewModel CafeWeekBlocks { get; }
    public CafeMonthReportViewModel CafeMonthReport { get; }
    public CafeYearReportViewModel CafeYearReport { get; }
    public CafeYearTableViewModel CafeYearTable { get; }

    public SimpleCommand SelectBakeryCommand { get; }
    public SimpleCommand SelectCafeCommand { get; }
    public SimpleCommand SelectInhousesCommand { get; }
    public SimpleCommand SelectExtraCommand { get; }
    public SimpleCommand SelectCustomCommand { get; }
    public SimpleCommand BackCommand { get; }

    public SimpleCommand RefreshBakeryDailyCommand { get; }
    public SimpleCommand RefreshCafeDailyCommand { get; }

    public SimpleCommand SaveBakeryDailyExtrasCommand { get; }
    public SimpleCommand SaveCafeDailyExtrasCommand { get; }
    public ParamCommand SelectDepartmentCommand { get; }

    private static int CoerceTabIndex(object? parameter)
    {
        if (parameter is int i) return i < 0 ? 0 : i;
        if (parameter is string s && int.TryParse(s, out var parsed)) return parsed < 0 ? 0 : parsed;
        return 0;
    }

    private void RefreshExtraDepartments()
    {
        _extraDepartments.Clear();
        foreach (var d in Config.Departments)
        {
            if (!d.Active) continue;
            _extraDepartments.Add(d);
        }
        RaisePropertyChanged(nameof(ExtraDepartments));
        SelectDepartmentCommand.RaiseCanExecuteChanged();
    }

    private void LoadFixedDepartmentIds()
    {
        _bakeryDepartmentId = 0;
        _cafeDepartmentId = 0;
        foreach (var d in _db.ListDepartments())
        {
            if (string.Equals(d.Name, "Bakery", StringComparison.OrdinalIgnoreCase)) _bakeryDepartmentId = d.Id;
            if (string.Equals(d.Name, "Cafe", StringComparison.OrdinalIgnoreCase)) _cafeDepartmentId = d.Id;
        }
    }

	    private void SetActiveDepartment(long departmentId, string? name)
	    {
        if (departmentId == 0) return;
        _activeDepartmentId = departmentId;
        ActiveDepartmentName = string.IsNullOrWhiteSpace(name) ? "" : name.Trim();
        RefreshActiveShiftDefs();

        Bakery.DepartmentId = departmentId;
        Suppliers.DepartmentId = departmentId;
        Banks.DepartmentId = departmentId;
        InhouseContacts.DepartmentId = departmentId;
        BakeryDailyTable.DepartmentId = departmentId;
        BakeryWeekTable.DepartmentId = departmentId;
        BakeryWeekTable.ActiveDepartmentNameForExport = ActiveDepartmentName;
        BakeryMonthTable.DepartmentId = departmentId;
        BakeryMonthReport.DepartmentId = departmentId;
        BakeryYearReport.DepartmentId = departmentId;
        BakeryIncomeExpensesSheet.DepartmentId = departmentId;

        // Avoid heavy refresh storms on department selection (can freeze/crash on slower machines).
        // Refresh only the currently visible daily view; other views refresh when user opens them.
	        try
	        {
	            BakeryDailyTable.Refresh();
	        }
	        catch
	        {
	            // Keep app alive; details are captured by global crash log when fatal.
	        }

	        ShowExportMenuCommand.RaiseCanExecuteChanged();
	    }

	    private void ShowExportMenu()
	    {
	        if (_activeDepartmentId == 0) return;

	        ExportMenu.Items.Clear();

	        void Add(string title, Action exportAction)
	        {
	            ExportMenu.Items.Add(new ExportMenuItem(title, new SimpleCommand(() =>
	            {
	                ExportMenu.IsOpen = false;
	                ConfirmDialogService.ConfirmSave(exportAction, "Do you want to export this report?");
	            })));
	        }

	        // Reports (PDF)
	        Add("Weekly report (PDF)", () => BakeryWeekTable.ExportPdfCommand.Execute(null));
	        Add("Monthly report (PDF)", () => BakeryMonthReport.ExportPdfCommand.Execute(null));
	        Add("Year report (PDF)", () => BakeryYearReport.ExportPdfCommand.Execute(null));

	        // Lists (PDF)
	        Add("Banks list (PDF)", ExportBanksPdf);
	        Add("Suppliers list (PDF)", ExportSuppliersPdf);
	        Add("Inhouse (PDF)", ExportInhousePdf);

	        ExportMenu.IsOpen = true;
	    }

	    private void ExportBanksPdf()
	    {
	        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
	        var path = WeeklyPdfExporter.GetDefaultListOutputPath(companyName, ActiveDepartmentName, "Banks", ".pdf");
	        var title = $"{companyName} • {ActiveDepartmentName} • Banks";
	        var lines = Banks.Banks
	            .Where(b => b.Id != 0)
	            .Select(b => $"{b.Name}  |  {b.AccountNumber}  |  {(b.Active ? "Active" : "Inactive")}")
	            .ToList();
	        SimplePdf.WriteReport(path, title, lines);
	        StatusText = $"Saved: {path}";
	        ConfirmDialogService.ShowInfo("Export complete", path);
	    }

	    private void ExportSuppliersPdf()
	    {
	        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
	        var path = WeeklyPdfExporter.GetDefaultListOutputPath(companyName, ActiveDepartmentName, "Suppliers", ".pdf");
	        var title = $"{companyName} • {ActiveDepartmentName} • Suppliers";
	        var lines = Suppliers.Suppliers
	            .Where(s => s.Id != 0)
	            .Select(s => $"{s.Name}  |  {s.Phone}  |  {s.BankName}  |  {s.AccountNumber}  |  {(s.Active ? "Active" : "Inactive")}")
	            .ToList();
	        SimplePdf.WriteReport(path, title, lines);
	        StatusText = $"Saved: {path}";
	        ConfirmDialogService.ShowInfo("Export complete", path);
	    }

	    private void ExportInhousePdf()
	    {
	        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
	        var path = WeeklyPdfExporter.GetDefaultListOutputPath(companyName, ActiveDepartmentName, "Inhouse", ".pdf");
	        var title = $"{companyName} • {ActiveDepartmentName} • Inhouse";
	        var lines = InhouseContacts.Rows
	            .Where(r => r.Id != 0)
	            .Select(r => $"{r.FullName}  |  {r.Phone}  |  {(r.Active ? "Active" : "Inactive")}")
	            .ToList();
	        SimplePdf.WriteReport(path, title, lines);
	        StatusText = $"Saved: {path}";
	        ConfirmDialogService.ShowInfo("Export complete", path);
	    }

    private void RefreshActiveShiftDefs()
    {
        Shift0Name = "AM";
        Shift1Name = "PM";
        HasSecondShift = true;

        if (_activeDepartmentId == 0) return;
        var defs = _db.ListDepartmentShifts(_activeDepartmentId);
        var s0 = defs.FirstOrDefault(d => d.ShiftIndex == 0);
        var s1 = defs.FirstOrDefault(d => d.ShiftIndex == 1);

        if (s0 is not null && !string.IsNullOrWhiteSpace(s0.Name)) Shift0Name = s0.Name.Trim();
        if (s1 is not null && !string.IsNullOrWhiteSpace(s1.Name)) Shift1Name = s1.Name.Trim();
        HasSecondShift = s1?.Enabled ?? true;
    }

    private void RefreshSetupState()
    {
        if (!IsSignedIn)
        {
            CanEnterDashboard = false;
            return;
        }

        var activeDepartments = Config.Departments.Where(d => d.Active).ToList();
        if (activeDepartments.Count == 0)
        {
            CanEnterDashboard = false;
            if (SelectedMainTabIndex == 3) SelectedMainTabIndex = 1; // Setup
            return;
        }

        foreach (var dept in activeDepartments)
        {
            var defs = _db.ListDepartmentShifts(dept.Id);
            var amEnabled = defs.FirstOrDefault(d => d.ShiftIndex == 0)?.Enabled ?? true;
            var pmEnabled = defs.FirstOrDefault(d => d.ShiftIndex == 1)?.Enabled ?? true;
            if (!amEnabled && !pmEnabled)
            {
                CanEnterDashboard = false;
                if (SelectedMainTabIndex == 3) SelectedMainTabIndex = 2;
                return;
            }
        }

        CanEnterDashboard = true;
    }
}
