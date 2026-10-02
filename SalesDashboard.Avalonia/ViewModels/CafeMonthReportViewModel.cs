using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;
using System.Globalization;
using System.Linq;

namespace SalesDashboard.Avalonia;

public sealed class CafeMonthReportViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private DateTimeOffset _month = DateTimeOffset.Now;
    private decimal _rent;
    private decimal _payroll;
    private string _rentText = "0";
    private string _payrollText = "0";
    private MonthSourceOption? _rentSource;
    private MonthSourceOption? _payrollSource;
    private bool _isLocked;
    private string _lastExportPath = "";
    private MonthOption _selectedMonthOption = new(DateTimeOffset.Now.Month, DateTimeOffset.Now.ToString("MMMM", CultureInfo.InvariantCulture));
    private int _selectedYear;

    public CafeMonthReportViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
    {
        _db = db;
        _adjustments = adjustments;
        Rows = new ObservableCollection<BakeryWeekBlockRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SetThisMonthCommand = new SimpleCommand(SetThisMonth);
        SaveAdjustmentsCommand = new SimpleCommand(SaveAdjustments);
        UnlockCommand = new SimpleCommand(Unlock, () => IsLocked);
        ExportPdfCommand = new SimpleCommand(ExportPdf);
        MonthOptions = new ObservableCollection<MonthOption>(
            Enumerable.Range(1, 12).Select(m => new MonthOption(m, CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(m))));
        var nowYear = DateTimeOffset.Now.Year;
        YearOptions = new ObservableCollection<int>(Enumerable.Range(nowYear - 5, 11));
        _selectedYear = _month.Year;
        _selectedMonthOption = MonthOptions.First(x => x.Month == _month.Month);
        Refresh();
    }

    public DateTimeOffset Month
    {
        get => _month;
        set { _month = value; RaisePropertyChanged(); }
    }

    public ObservableCollection<MonthOption> MonthOptions { get; }
    public ObservableCollection<int> YearOptions { get; }

    public MonthOption SelectedMonthOption
    {
        get => _selectedMonthOption;
        set
        {
            if (Equals(_selectedMonthOption, value)) return;
            _selectedMonthOption = value;
            RaisePropertyChanged();
            UpdateMonthFromSelectionsAndRefresh();
        }
    }

    public int SelectedYear
    {
        get => _selectedYear;
        set
        {
            if (_selectedYear == value) return;
            _selectedYear = value;
            RaisePropertyChanged();
            UpdateMonthFromSelectionsAndRefresh();
        }
    }

    public decimal Rent
    {
        get => _rent;
        private set { _rent = value; RaisePropertyChanged(); }
    }

    public decimal Payroll
    {
        get => _payroll;
        private set { _payroll = value; RaisePropertyChanged(); }
    }

    public string RentText
    {
        get => _rentText;
        set
        {
            if (_rentText == value) return;
            _rentText = value;
            RaisePropertyChanged();
            if (TryParseMoney(_rentText, out var parsed)) Rent = parsed;
        }
    }

    public string PayrollText
    {
        get => _payrollText;
        set
        {
            if (_payrollText == value) return;
            _payrollText = value;
            RaisePropertyChanged();
            if (TryParseMoney(_payrollText, out var parsed)) Payroll = parsed;
        }
    }

    public ObservableCollection<MonthSourceOption> SourceOptions { get; } = new();

    public MonthSourceOption? RentSource
    {
        get => _rentSource;
        set { _rentSource = value; RaisePropertyChanged(); }
    }

    public MonthSourceOption? PayrollSource
    {
        get => _payrollSource;
        set { _payrollSource = value; RaisePropertyChanged(); }
    }

    public ObservableCollection<BakeryWeekBlockRow> Rows { get; }
    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SetThisMonthCommand { get; }
    public SimpleCommand SaveAdjustmentsCommand { get; }
    public SimpleCommand UnlockCommand { get; }
    public SimpleCommand ExportPdfCommand { get; }

    public string LastExportPath
    {
        get => _lastExportPath;
        private set { _lastExportPath = value; RaisePropertyChanged(); }
    }

    // Set by MainWindowViewModel when switching departments (so exports go to the right folder name).
    public string ActiveDepartmentNameForExport { get; set; } = "Cafe";

    public string ReportTitle
    {
        get
        {
            var monthDate = DateOnly.FromDateTime(Month.DateTime);
            return $"CAFE {monthDate:MMMM yyyy} REPORT".ToUpperInvariant();
        }
    }

    public bool IsLocked
    {
        get => _isLocked;
        private set
        {
            if (_isLocked == value) return;
            _isLocked = value;
            RaisePropertyChanged();
            UnlockCommand.RaiseCanExecuteChanged();
        }
    }

    private static BakeryWeekBlockRow Row(string label, decimal value, decimal? average = null, string? background = null, string? foreground = null)
        => new()
        {
            Label = label,
            Value = value,
            Average = average,
            Background = background,
            Foreground = foreground,
        };

    private void SetThisMonth()
    {
        var now = DateTimeOffset.Now;
        _selectedYear = now.Year;
        _selectedMonthOption = MonthOptions.First(x => x.Month == now.Month);
        RaisePropertyChanged(nameof(SelectedYear));
        RaisePropertyChanged(nameof(SelectedMonthOption));
        Month = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, now.Offset);
        Refresh();
    }

    private void UpdateMonthFromSelectionsAndRefresh()
    {
        var next = new DateTimeOffset(SelectedYear, SelectedMonthOption.Month, 1, 0, 0, 0, Month.Offset);
        if (Month.Year == next.Year && Month.Month == next.Month) return;
        Month = next;
        Refresh();
    }

    public void Refresh() => Refresh(loadInputsFromDb: true);

    private void Refresh(bool loadInputsFromDb)
    {
        var monthDate = DateOnly.FromDateTime(Month.DateTime);
        var start = new DateOnly(monthDate.Year, monthDate.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        var entries = _db.ListShiftEntries(Department.Cafe, start, end);
        var dayAdjustments = _db.ListDayAdjustments(Department.Cafe, start, end);
        var daily = CafeReportCalculator.BuildDailyTotals(start, end, entries, dayAdjustments);

        var week1Start = start;
        var week2Start = start.AddDays(7);
        var week3Start = start.AddDays(14);
        var week4Start = start.AddDays(21);

        var (m1, e1) = _adjustments.GetCafeWeekAdjustments(week1Start);
        var (m2, e2) = _adjustments.GetCafeWeekAdjustments(week2Start);
        var (m3, e3) = _adjustments.GetCafeWeekAdjustments(week3Start);
        var (m4, e4) = _adjustments.GetCafeWeekAdjustments(week4Start);

        var weeks = new List<CafeWeekReport>
        {
            CafeReportCalculator.Week(week1Start, Min(end, week1Start.AddDays(6)), daily, m1, e1),
            CafeReportCalculator.Week(week2Start, Min(end, week2Start.AddDays(6)), daily, m2, e2),
            CafeReportCalculator.Week(week3Start, Min(end, week3Start.AddDays(6)), daily, m3, e3),
            CafeReportCalculator.Week(week4Start, end, daily, m4, e4),
        };

        var (rent, payroll, rentSourceId, payrollSourceId) = _adjustments.GetCafeMonthAdjustments(start.Year, start.Month);
        Rent = rent;
        Payroll = payroll;
        IsLocked = _adjustments.HasCafeMonthAdjustments(start.Year, start.Month);

        // Rebuild source options
        var allBanks = _db.ListBanks((long)Department.Cafe).Where(b => b.Id != 0 && b.Active).ToList();
        SourceOptions.Clear();
        SourceOptions.Add(new MonthSourceOption { Id = 0, Name = "Cash" });
        foreach (var b in allBanks) SourceOptions.Add(new MonthSourceOption { Id = b.Id, Name = b.Name });
        RentSource = SourceOptions.FirstOrDefault(x => x.Id == rentSourceId) ?? SourceOptions[0];
        PayrollSource = SourceOptions.FirstOrDefault(x => x.Id == payrollSourceId) ?? SourceOptions[0];

        if (loadInputsFromDb)
        {
            RentText = FormatMoney(rent);
            PayrollText = FormatMoney(payroll);
        }

        // Include all saved weekly account payable amounts within the month (user can pick any week start date).
        var momoTotal = _adjustments.ListCafeWeekAdjustments(start, end).Sum(x => x.momoCharges);
        var report = CafeReportCalculator.Month(start.Year, start.Month, weeks, Rent, Payroll);

        var visaBk = entries.Sum(x => x.Visa);
        var visaEquity = entries.Sum(x => x.Equity ?? 0m);
        var visaBpr = entries.Sum(x => x.Bpr ?? 0m);
        var vubaVubaNet = entries.Sum(x => x.VubaVubaNetReceived ?? 0m);
        var extraIncome = dayAdjustments.Sum(x => x.ExtraIncome);

        // Adjust bank values for rent/payroll source
        var rentFromCash = (RentSource?.Id ?? 0) == 0 ? Rent : 0m;
        var payrollFromCash = (PayrollSource?.Id ?? 0) == 0 ? Payroll : 0m;
        var realNet = report.NetProfits - Rent - Payroll;

        var daysInMonth = DateTime.DaysInMonth(start.Year, start.Month);
        var avgDivisor = daysInMonth <= 0 ? 1 : daysInMonth;

        Rows.Clear();
        Rows.Add(Row("TOTAL SALES", report.TotalSales, report.TotalSales / avgDivisor, "#2E6B3E", "#101010"));
        Rows.Add(Row("TOTAL PAYOUTS/ DAILY", report.TotalPayouts, report.TotalPayouts / avgDivisor, "#C49A2F", "#101010"));
        Rows.Add(Row("GROSS PROFITS", report.GrossProfits, report.GrossProfits / avgDivisor, "#1D4B8F", "#E7EDF6"));

        Rows.Add(Row("SHORT", report.Shorts, null, "#8B1C2A", "#E7EDF6"));
        Rows.Add(Row("PERCENTAGES OUT", report.PercentagesOut, null, "#8B1C2A", "#E7EDF6"));
        Rows.Add(Row("ADVANCE", momoTotal, null, "#8B1C2A", "#E7EDF6"));
        Rows.Add(Row("TOTAL", report.Shorts + report.PercentagesOut + momoTotal, null, "#8B1C2A", "#E7EDF6"));

        Rows.Add(Row("VISA BK", visaBk, null, "#2E6B3E", "#101010"));
        Rows.Add(Row("VISA BPR", visaBpr, null, "#2E6B3E", "#101010"));
        Rows.Add(Row("VISA EQUITY", visaEquity, null, "#2E6B3E", "#101010"));
        Rows.Add(Row("INHOUSE", report.Inhouse, null, "#2E6B3E", "#101010"));
        Rows.Add(Row("VUBA VUBA", report.VubaVubaNet, null, "#2E6B3E", "#101010"));
        Rows.Add(Row("TOTAL DAILY DEPOSITED", report.MoneyDepositedPhone, null, "#2E6B3E", "#101010"));
        Rows.Add(Row("EXPENSES/ WEEKLY", report.ExpensesWeekly, null, "#8B1C2A", "#E7EDF6"));
        Rows.Add(Row("SAVINGS", report.Savings, null, "#E0B84E", "#101010"));
        Rows.Add(Row("NET PROFITS", report.NetProfits, null, "#1D4B8F", "#E7EDF6"));

        if (Rent > 0 || Payroll > 0)
        {
            if (Rent > 0) Rows.Add(Row("RENT", Rent, null, "#8B1C2A", "#E7EDF6"));
            if (Payroll > 0) Rows.Add(Row("PAYROLL", Payroll, null, "#8B1C2A", "#E7EDF6"));
            Rows.Add(Row("REAL NET", realNet, null, "#1D4B8F", "#E7EDF6"));
        }

        Rows.Add(Row("MISSING", report.Missing, null, "#E0B84E", "#101010"));

        // Keep month/year selectors in sync if Month was set programmatically.
        if (SelectedYear != start.Year)
        {
            _selectedYear = start.Year;
            RaisePropertyChanged(nameof(SelectedYear));
        }
        if (SelectedMonthOption.Month != start.Month)
        {
            _selectedMonthOption = MonthOptions.First(x => x.Month == start.Month);
            RaisePropertyChanged(nameof(SelectedMonthOption));
        }
    }

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;

    private void SaveAdjustments()
    {
        if (IsLocked) return;

        var monthDate = DateOnly.FromDateTime(Month.DateTime);
        if (TryParseMoney(RentText, out var rent)) Rent = rent;
        if (TryParseMoney(PayrollText, out var payroll)) Payroll = payroll;
        ConfirmDialogService.ConfirmSave(() =>
        {
            var rentSourceId = RentSource?.Id ?? 0L;
            var payrollSourceId = PayrollSource?.Id ?? 0L;
            _adjustments.UpsertCafeMonthAdjustments(monthDate.Year, monthDate.Month, Rent, Payroll, rentSourceId, payrollSourceId);
            IsLocked = true;
            RentText = FormatMoney(Rent);
            PayrollText = FormatMoney(Payroll);
            Refresh(loadInputsFromDb: false);
        });
    }

    private void Unlock()
    {
        var monthDate = DateOnly.FromDateTime(Month.DateTime);
        if (!_adjustments.HasCafeMonthAdjustments(monthDate.Year, monthDate.Month))
        {
            IsLocked = false;
            return;
        }

        ConfirmDialogService.ConfirmUnlockManager(_db, () =>
        {
            IsLocked = false;
        });
    }

    private void ExportPdf()
    {
        var monthDate = DateOnly.FromDateTime(Month.DateTime);
        var deptName = string.IsNullOrWhiteSpace(ActiveDepartmentNameForExport) ? "Cafe" : ActiveDepartmentNameForExport;
        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
        var companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
        var title = $"{companyName} • {deptName} • {monthDate:yyyy-MM}";
        var path = WeeklyPdfExporter.GetDefaultMonthlyOutputPath(companyName, deptName, monthDate.Year, monthDate.Month);
        WeeklyPdfExporter.ExportSummaryBlocks(path, companyLogoPath, title, Rows.ToList());
        LastExportPath = path;
        ConfirmDialogService.ShowInfo("Export complete", path);
    }

    private static string FormatMoney(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static bool TryParseMoney(string? text, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(text)) return true;
        var trimmed = text.Trim();
        var styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint;
        if (decimal.TryParse(trimmed, styles, CultureInfo.CurrentCulture, out value)) return true;
        if (decimal.TryParse(trimmed, styles, CultureInfo.InvariantCulture, out value)) return true;
        return false;
    }
}
