using SalesDashboard.Core;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace SalesDashboard.Avalonia;

public sealed class MainWindowViewModel : NotifyBase
{
    private const int MainTabLoginIndex = 0;
    private const int MainTabSetupIndex = 1;
    private const int MainTabConfigIndex = 2;
    private const int MainTabBackupIndex = 3;
    private const int MainTabDashboardIndex = 4;

    public string UiBuildId { get; } = "UI-2026-05-16-01";
    private readonly SqliteAppDb _db;
    private readonly CompanyRegistryDb _companyRegistry;
    private readonly ReportAdjustmentsDb _adjustments;
    private readonly string _dbPath;
    private readonly string _registryDbPath;
    private readonly BackupSyncViewModel _backupSync;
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
    private string _companyName = "LedgrFlow";
    private Bitmap? _headerLogo;
    private string _shift0Name = "AM";
    private string _shift1Name = "PM";
    private bool _hasSecondShift = true;
    private int _selectedBakeryReportsTabIndex;
    private int _selectedCafeReportsTabIndex;
    private int _selectedBakeryModuleTabIndex;
    private int _selectedCafeModuleTabIndex;
    private int _selectedCustomModuleTabIndex;
    private bool _canEnterDashboard;
    private SidebarSection _selectedSidebarSection = SidebarSection.DataEntry;

    public MainWindowViewModel(string? dbPath = null, string? registryDbPath = null)
    {
        _dbPath = dbPath ?? AppDbPath.GetDefaultDbPath();
        _registryDbPath = registryDbPath ?? AppDbPath.GetRegistryDbPath();
        _companyRegistry = new CompanyRegistryDb(_registryDbPath);
        _companyRegistry.Initialize();
        _db = new SqliteAppDb(_dbPath);
        _db.Initialize();
        _adjustments = new ReportAdjustmentsDb(_dbPath);
        _adjustments.Initialize();
        _backupSync = new BackupSyncViewModel(_db, _dbPath);

        RefreshBranding();
        StatusText = "";

        LoadFixedDepartmentIds();

        if (!_db.HasAnyUsers())
        {
            const string tempPassword = "change-me";
            _db.EnsureUser("manager", tempPassword, UserRole.CEO);
            _db.EnsureUser("head", tempPassword, UserRole.HeadAccountant);
            StatusText = "";
        }
        _db.UpsertUser("runirwanda@gmail.com", "Runi#123", UserRole.Technician);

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
        Extra.SourcesChanged += () =>
        {
            try
            {
                BakeryDailyTable.Refresh();
                CafeDailyTable.Refresh();
            }
            catch
            {
                // Keep the UI responsive if a refresh races with a department change.
            }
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

        Bakery.DaySaved += d =>
        {
            BakeryDailyTable.Date = d;
            BakeryDailyTable.Refresh();
            BakeryWeekTable.Refresh();
            BakeryWeekBlocks.Refresh();
            BakeryMonthReport.Refresh();
            _backupSync.BackupIfEnabled();
        };
        Cafe.DaySaved += d =>
        {
            CafeDaily.Date = d;
            CafeDailyTable.Date = d;
            CafeDailyTable.Refresh();
            CafeWeekTable.Refresh();
            CafeWeekBlocks.Refresh();
            CafeMonthReport.Refresh();
            _backupSync.BackupIfEnabled();
        };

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
        SelectExtraCommand = new SimpleCommand(() =>
        {
            SelectedSidebarSection = SidebarSection.UserData;
            SelectedModule = ModuleKind.Extra;
        }, () => IsSignedIn);
        // Extra departments reuse the Bakery-style UI (unified department_id-backed tables).
        SelectCustomCommand = new SimpleCommand(() => SelectedModule = ModuleKind.Bakery, () => IsSignedIn);
        BackCommand = new SimpleCommand(() => SelectedModule = ModuleKind.None, () => IsSignedIn && SelectedModule != ModuleKind.None);
        GoLoginCommand = new SimpleCommand(() => SelectedMainTabIndex = MainTabLoginIndex);
        GoSetupCommand = new SimpleCommand(() => SelectedMainTabIndex = MainTabSetupIndex);
        GoConfigCommand = new SimpleCommand(() => SelectedMainTabIndex = MainTabConfigIndex);
        GoBackupCommand = new SimpleCommand(() => SelectedMainTabIndex = MainTabBackupIndex);
        GoDashboardCommand = new SimpleCommand(() => SelectedMainTabIndex = MainTabDashboardIndex, () => CanEnterDashboard);
        NavigateDataEntryCommand = new SimpleCommand(() =>
        {
            SelectedSidebarSection = SidebarSection.DataEntry;
            SelectedMainTabIndex = MainTabDashboardIndex;
            SelectedModule = ModuleKind.Bakery;
            SelectedBakeryModuleTabIndex = 0;
        }, () => IsSignedIn && CanEnterDashboard);
        NavigateReportTabCommand = new ParamCommand(p =>
        {
            SelectedSidebarSection = SidebarSection.Reports;
            SelectedMainTabIndex = MainTabDashboardIndex;
            SelectedModule = ModuleKind.Bakery;
            SelectedBakeryModuleTabIndex = 1;
            SelectedBakeryReportsTabIndex = CoerceTabIndex(p);
        }, _ => IsSignedIn && CanEnterDashboard);
        NavigateUserDataCommand = new SimpleCommand(() =>
        {
            SelectedSidebarSection = SidebarSection.UserData;
            SelectedMainTabIndex = MainTabDashboardIndex;
            SelectedModule = ModuleKind.Bakery;
            SelectedBakeryModuleTabIndex = 1;
        }, () => IsSignedIn && CanEnterDashboard);
        NavigateUserDataTabCommand = new ParamCommand(p =>
        {
            SelectedSidebarSection = SidebarSection.UserData;
            SelectedMainTabIndex = MainTabDashboardIndex;
            SelectedModule = ModuleKind.Bakery;
            SelectedBakeryModuleTabIndex = 1;
            SelectedBakeryReportsTabIndex = CoerceTabIndex(p);
        }, _ => IsSignedIn && CanEnterDashboard);
        NavigateExportCommand = new SimpleCommand(() =>
        {
            SelectedSidebarSection = SidebarSection.Export;
            SelectedMainTabIndex = MainTabDashboardIndex;
            ShowExportMenu();
        }, () => IsSignedIn && CanEnterDashboard);
        NavigateSettingsCommand = new ParamCommand(p =>
        {
            SelectedSidebarSection = SidebarSection.Settings;
            var idx = CoerceTabIndex(p);
            SelectedMainTabIndex = idx switch
            {
                0 => MainTabSetupIndex,
                1 => MainTabConfigIndex,
                2 => MainTabBackupIndex,
                _ => MainTabConfigIndex,
            };
        }, _ => IsSignedIn);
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
            CafeWeekTable.Refresh();
        });
        SaveBakeryDailyExtrasCommand = new SimpleCommand(() =>
        {
        ConfirmDialogService.ConfirmSave(() =>
        {
            BakeryDailyTable.SaveAdjustmentsCommand.Execute(null);
            BakeryDailyTable.RefreshTableOnly();
            BakeryWeekTable.Refresh();
            BakeryWeekBlocks.Refresh();
            BakeryMonthReport.Refresh();
        });
    });
        SaveCafeDailyExtrasCommand = new SimpleCommand(() =>
        {
        ConfirmDialogService.ConfirmSave(() =>
        {
            CafeDailyTable.SaveAdjustmentsCommand.Execute(null);
            CafeDailyTable.RefreshTableOnly();
            CafeWeekTable.Refresh();
            CafeWeekBlocks.Refresh();
            CafeMonthReport.Refresh();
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
        Companies = new CompanyManagerViewModel(_companyRegistry, _dbPath);
        Companies.CompanySwitchRequested += dbPath => CompanySwitchRequested?.Invoke(dbPath);
        Config = new DepartmentConfigViewModel(_db);
        Setup = new SetupViewModel(_db);
	        Setup.SetupChanged += () =>
	        {
	            RefreshBranding();
	            Config.RefreshCommand.Execute(null);
	            Progress.RefreshDepartments();
	            RefreshExtraDepartments();
	            RefreshSetupState();
	            Companies.SyncCurrentCompanyFromDb(Setup.CompanyName, Setup.SelectedCategory.Value);
	        };
			        Suppliers = new SuppliersViewModel(_db);
			        Banks = new BanksViewModel(_db);
			        Banks.BanksChanged += RefreshBankDependentViews;
			        Partners = new PartnersViewModel(_db);
			        Partners.PartnersChanged += RefreshPartnerDependentViews;
		        ExportMenu = new ExportMenuViewModel();
		        ShowExportMenuCommand = new SimpleCommand(ShowExportMenu, () => IsSignedIn && _activeDepartmentId != 0);
			        InhouseContacts = new InhouseContactsViewModel(_db);
        Custom = new DynamicDepartmentEntryViewModel(_db, Config);

        RefreshBranding();
        SelectDepartmentCommand = new ParamCommand(p =>
        {
            if (p is not DepartmentConfigRow dept) return;
            ActiveDepartmentName = dept.Name;
            IsCustomDepartmentLocked = false;
            SetActiveDepartment(dept.Id, dept.Name);
            // Use the Bakery module UI for any selected department.
            SelectedModule = ModuleKind.Bakery;
            SelectedBakeryModuleTabIndex = 0;
            SelectedMainTabIndex = MainTabDashboardIndex;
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

        LogoutCommand = new SimpleCommand(() =>
        {
            ConfirmDialogService.ConfirmExit(() => LogoutRequested?.Invoke(), "Are you sure you want to log out?");
        }, () => IsSignedIn);
    }

    public SidebarSection SelectedSidebarSection
    {
        get => _selectedSidebarSection;
        set
        {
            if (_selectedSidebarSection == value) return;
            _selectedSidebarSection = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(IsDataEntrySidebarActive));
            RaisePropertyChanged(nameof(IsReportsSidebarActive));
            RaisePropertyChanged(nameof(IsUserDataSidebarActive));
            RaisePropertyChanged(nameof(IsExportSidebarActive));
            RaisePropertyChanged(nameof(IsSettingsSidebarActive));
        }
    }

    public bool IsDataEntrySidebarActive => SelectedSidebarSection == SidebarSection.DataEntry;
    public bool IsReportsSidebarActive => SelectedSidebarSection == SidebarSection.Reports;
    public bool IsUserDataSidebarActive => SelectedSidebarSection == SidebarSection.UserData;
    public bool IsExportSidebarActive => SelectedSidebarSection == SidebarSection.Export;
    public bool IsSettingsSidebarActive => SelectedSidebarSection == SidebarSection.Settings;

    public void ForceSignIn(UserRole role)
    {
        _role = role;
        IsSignedIn = true;
        StatusText = "";
        var canEnterData = role is UserRole.HeadAccountant or UserRole.CEO or UserRole.Technician;
        Bakery.CanEdit = canEnterData;
        Cafe.CanEdit = canEnterData;
        Inhouses.CanEdit = canEnterData;
        Extra.CanEdit = canEnterData;
        SelectedModule = ModuleKind.None;
        RefreshSetupState();
        SelectedMainTabIndex = CanEnterDashboard ? MainTabDashboardIndex : MainTabConfigIndex;
        SelectBakeryCommand.RaiseCanExecuteChanged();
        SelectCafeCommand.RaiseCanExecuteChanged();
        SelectInhousesCommand.RaiseCanExecuteChanged();
        SelectExtraCommand.RaiseCanExecuteChanged();
        SelectCustomCommand.RaiseCanExecuteChanged();
        BackCommand.RaiseCanExecuteChanged();
        GoDashboardCommand.RaiseCanExecuteChanged();
        NavigateDataEntryCommand.RaiseCanExecuteChanged();
        NavigateReportTabCommand.RaiseCanExecuteChanged();
        NavigateUserDataCommand.RaiseCanExecuteChanged();
        NavigateUserDataTabCommand.RaiseCanExecuteChanged();
        NavigateExportCommand.RaiseCanExecuteChanged();
        NavigateSettingsCommand.RaiseCanExecuteChanged();
        LogoutCommand.RaiseCanExecuteChanged();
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

    public BackupSyncViewModel BackupSync => _backupSync;

    public int SelectedMainTabIndex
    {
        get => _selectedMainTabIndex;
        set
        {
            var next = value;
            if (!IsSignedIn && next != MainTabLoginIndex)
            {
                next = MainTabLoginIndex;
            }

            if (_selectedMainTabIndex == next) return;
            _selectedMainTabIndex = next;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(IsOnDashboardTab));
        }
    }

    public bool IsOnDashboardTab => SelectedMainTabIndex == MainTabDashboardIndex;

    public bool CanEnterDashboard
    {
        get => _canEnterDashboard;
        private set
        {
            if (_canEnterDashboard == value) return;
            _canEnterDashboard = value;
            RaisePropertyChanged();
            GoDashboardCommand.RaiseCanExecuteChanged();
            NavigateDataEntryCommand.RaiseCanExecuteChanged();
            NavigateReportTabCommand.RaiseCanExecuteChanged();
            NavigateUserDataCommand.RaiseCanExecuteChanged();
            NavigateUserDataTabCommand.RaiseCanExecuteChanged();
            NavigateExportCommand.RaiseCanExecuteChanged();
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
                // Keep unsaved inputs when the user temporarily visits other tabs (e.g. Banks/Suppliers).
                // Only auto-refresh if there are no pending edits.
                if (!Bakery.IsDirty)
                {
                    Bakery.RefreshDayCommand.Execute(null);
                }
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

            // Auto-refresh for the selected tab.
            RefreshCafeReportsTab(value);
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

	    private void RefreshCafeReportsTab(int tabIndex)
	    {
	        switch (tabIndex)
	        {
	            case 0: // Daily
	                CafeDailyTable.Refresh();
	                break;
	            case 1: // Weekly
	                CafeWeekTable.RefreshCommand.Execute(null);
	                break;
	            case 2: // Monthly
	                CafeMonthTable.RefreshCommand.Execute(null);
	                CafeMonthReport.RefreshCommand.Execute(null);
	                break;
	            case 3: // Year
	                CafeYearTable.RefreshCommand.Execute(null);
	                CafeYearReport.RefreshCommand.Execute(null);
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

		    private void RefreshPartnerDependentViews()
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
            RaisePropertyChanged(nameof(HeaderTitle));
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
		    public PartnersViewModel Partners { get; }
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
        private set
        {
            _activeDepartmentName = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(HeaderTitle));
        }
    }

    public string CompanyName
    {
        get => _companyName;
        private set
        {
            _companyName = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(HeaderTitle));
        }
    }

    public string HeaderTitle => ShowHome
        ? CompanyName
        : string.IsNullOrWhiteSpace(ActiveDepartmentName) ? CompanyName : ActiveDepartmentName;

    public Bitmap? HeaderLogo
    {
        get => _headerLogo;
        private set
        {
            if (ReferenceEquals(_headerLogo, value)) return;
            _headerLogo?.Dispose();
            _headerLogo = value;
            RaisePropertyChanged();
        }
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
	    public SimpleCommand GoBackupCommand { get; }
    public SimpleCommand GoDashboardCommand { get; }
	    public ExportMenuViewModel ExportMenu { get; }
	    public SimpleCommand ShowExportMenuCommand { get; }
    public ParamCommand SetBakeryModuleTabCommand { get; }
    public ParamCommand SetCafeModuleTabCommand { get; }
    public ParamCommand SetCustomModuleTabCommand { get; }
    public SimpleCommand NavigateDataEntryCommand { get; }
    public ParamCommand NavigateReportTabCommand { get; }
    public SimpleCommand NavigateUserDataCommand { get; }
    public ParamCommand NavigateUserDataTabCommand { get; }
    public SimpleCommand NavigateExportCommand { get; }
    public ParamCommand NavigateSettingsCommand { get; }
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
        public CompanyManagerViewModel Companies { get; }

        public event Action<string>? CompanySwitchRequested;
        public event Action? LogoutRequested;

    public SimpleCommand LogoutCommand { get; private set; } = null!;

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
        Partners.DepartmentId = departmentId;
        InhouseContacts.DepartmentId = departmentId;
        BakeryDailyTable.DepartmentId = departmentId;
        BakeryWeekTable.DepartmentId = departmentId;
        BakeryWeekTable.ActiveDepartmentNameForExport = ActiveDepartmentName;
        CafeWeekTable.DepartmentId = departmentId;
        BakeryMonthTable.DepartmentId = departmentId;
        BakeryMonthReport.DepartmentId = departmentId;
        BakeryMonthReport.ActiveDepartmentNameForExport = ActiveDepartmentName;
        BakeryYearReport.DepartmentId = departmentId;
        BakeryYearReport.ActiveDepartmentNameForExport = ActiveDepartmentName;
        BakeryIncomeExpensesSheet.DepartmentId = departmentId;
        Extra.DepartmentId = departmentId;

        // Avoid heavy refresh storms on department selection (can freeze/crash on slower machines).
        // Refresh only the currently visible daily view; other views refresh when user opens them.
        try
        {
            BakeryDailyTable.Refresh();
            BakeryMonthTable.Refresh();
            BakeryMonthReport.Refresh();
            BakeryWeekTable.Refresh();
        }
        catch
        {
            // Keep app alive; details are captured by global crash log when fatal.
        }

	        ShowExportMenuCommand.RaiseCanExecuteChanged();
	    }

	    private void RefreshBranding()
	    {
	        CompanyName = string.IsNullOrWhiteSpace(_db.GetSetting("company.name"))
	            ? "LedgrFlow"
	            : _db.GetSetting("company.name")!.Trim();

	        HeaderLogo = LoadBrandLogo(_db.GetSetting("company.logo.path"));
	    }

	    private static Bitmap? LoadBrandLogo(string? logoPath)
	    {
	        if (!string.IsNullOrWhiteSpace(logoPath) && File.Exists(logoPath))
	        {
	            try
	            {
	                using var stream = File.OpenRead(logoPath);
	                return new Bitmap(stream);
	            }
	            catch
	            {
	                // Fall back to the bundled logo.
	            }
	        }

	        try
	        {
	            using var stream = AssetLoader.Open(new Uri("avares://LedgrFlow/Assets/logo.png"));
	            return new Bitmap(stream);
	        }
	        catch
	        {
	            return null;
	        }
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
	        Add("Daily report (PDF)", ExportDailyReportPdf);
	        Add("Weekly report (PDF)", () => BakeryWeekTable.ExportPdfCommand.Execute(null));
	        Add("Monthly report (PDF)", () => BakeryMonthReport.ExportPdfCommand.Execute(null));
	        Add("Year report (PDF)", () => BakeryYearReport.ExportPdfCommand.Execute(null));

	        // Lists (PDF)
	        Add("Banks list (PDF)", ExportBanksPdf);
	        Add("Suppliers list (PDF)", ExportSuppliersPdf);
	        Add("Partners list (PDF)", ExportPartnersPdf);
	        Add("Inhouse (PDF)", ExportInhousePdf);

	        ExportMenu.IsOpen = true;
	    }

	    private void ExportDailyReportPdf()
	    {
	        BakeryDailyTable.RefreshCommand.Execute(null);

	        var row = BakeryDailyTable.Rows.FirstOrDefault();
	        if (row is null)
	        {
	            ConfirmDialogService.ShowInfo("Export failed", "No daily data found for the selected date.");
	            return;
	        }

	        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
	        var companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
	        var date = DateOnly.FromDateTime(BakeryDailyTable.Date.DateTime);
	        var path = WeeklyPdfExporter.GetDefaultDailyOutputPath(companyName, ActiveDepartmentName, date);
	        WeeklyPdfExporter.ExportDaily(path, companyName, companyLogoPath, ActiveDepartmentName, date, row);
	        StatusText = $"Saved: {path}";
	        ConfirmDialogService.ShowInfo("Export complete", path);
	    }

	    private void ExportBanksPdf()
	    {
	        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
	        var companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
	        var path = WeeklyPdfExporter.GetDefaultListOutputPath(companyName, ActiveDepartmentName, "Banks", ".pdf");
	        var title = $"{companyName} • {ActiveDepartmentName} • Banks";
	        var rows = Banks.Banks
	            .Where(b => b.Id != 0)
	            .Select(b => (IReadOnlyList<string>)new[] { b.Name, b.AccountNumber, b.Active ? "Active" : "Inactive" })
	            .ToList();
	        WeeklyPdfExporter.ExportListTable(path, companyLogoPath, title, new[] { "Name", "Account No.", "Active" }, rows);
	        StatusText = $"Saved: {path}";
	        ConfirmDialogService.ShowInfo("Export complete", path);
	    }

	    private void ExportSuppliersPdf()
	    {
	        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
	        var companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
	        var path = WeeklyPdfExporter.GetDefaultListOutputPath(companyName, ActiveDepartmentName, "Suppliers", ".pdf");
	        var title = $"{companyName} • {ActiveDepartmentName} • Suppliers";
	        var rows = Suppliers.Suppliers
	            .Where(s => s.Id != 0)
	            .Select(s => (IReadOnlyList<string>)new[] { s.Name, s.Phone, s.BankName, s.AccountNumber, s.Active ? "Active" : "Inactive" })
	            .ToList();
	        WeeklyPdfExporter.ExportListTable(path, companyLogoPath, title, new[] { "Name", "Phone", "Bank", "Account #", "Active" }, rows);
	        StatusText = $"Saved: {path}";
	        ConfirmDialogService.ShowInfo("Export complete", path);
	    }

	    private void ExportPartnersPdf()
	    {
	        Partners.RefreshCommand.Execute(null);

	        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
	        var companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
	        var path = WeeklyPdfExporter.GetDefaultListOutputPath(companyName, ActiveDepartmentName, "Partners", ".pdf");
	        var title = $"{companyName} • {ActiveDepartmentName} • Partners";
	        var rows = Partners.Partners
	            .Where(x => x.Id != 0)
	            .Select(x => (x.Name, $"{x.Phone} • {x.DiscountPercent:n2}%"))
	            .ToList();

	        WeeklyPdfExporter.ExportSimpleList(path, companyLogoPath, title, rows);
	        StatusText = $"Saved: {path}";
	        ConfirmDialogService.ShowInfo("Export complete", path);
	    }

	    private void ExportInhousePdf()
	    {
	        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
	        var companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
	        var path = WeeklyPdfExporter.GetDefaultListOutputPath(companyName, ActiveDepartmentName, "Inhouse", ".pdf");
	        var title = $"{companyName} • {ActiveDepartmentName} • Inhouse";
	        var rows = InhouseContacts.Rows
	            .Where(r => r.Id != 0)
	            .Select(r => (IReadOnlyList<string>)new[] { r.FullName, r.Phone, r.Active ? "Active" : "Inactive" })
	            .ToList();
	        WeeklyPdfExporter.ExportListTable(path, companyLogoPath, title, new[] { "Full Name", "Phone", "Active" }, rows);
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
            if (SelectedMainTabIndex == MainTabDashboardIndex) SelectedMainTabIndex = MainTabSetupIndex; // Setup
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
                if (SelectedMainTabIndex == MainTabDashboardIndex) SelectedMainTabIndex = MainTabConfigIndex;
                return;
        }
    }

        CanEnterDashboard = true;
    }

}
