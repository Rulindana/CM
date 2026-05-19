using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;
using System.Linq;
using System.Globalization;

namespace SalesDashboard.Avalonia;

public sealed class BakeryMonthReportViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private long _departmentId;
    private DateTimeOffset _month = DateTimeOffset.Now;
    private decimal _rent;
    private decimal _payroll;
    private string _rentText = "0";
    private string _payrollText = "0";
    private bool _isLocked;
    private string _lastExportPath = "";
    private decimal? _totalSales;
    private decimal? _avgSalesPerDay;
    private decimal? _totalPayouts;
    private decimal? _avgPayoutsPerDay;
    private decimal? _grossProfits;
    private decimal? _avgGrossPerDay;
    private decimal? _shorts;
    private decimal? _momoCharges;
    private decimal? _shortsAndMomo;
    private decimal? _moneyDepositedPhone;
    private decimal? _expensesWeekly;
    private decimal? _savings;
    private decimal? _netProfits;
    private decimal? _missing;
    private MonthOption _selectedMonthOption = new(DateTimeOffset.Now.Month, DateTimeOffset.Now.ToString("MMMM", CultureInfo.InvariantCulture));
    private int _selectedYear;

    public BakeryMonthReportViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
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
        set { _month = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(ReportTitle)); }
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

    public long DepartmentId
    {
        get => _departmentId;
        set
        {
            if (_departmentId == value) return;
            _departmentId = value;
            RaisePropertyChanged();
            Refresh();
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

    public string ReportTitle
    {
        get
        {
            var monthDate = DateOnly.FromDateTime(Month.DateTime);
            return $"BAKERY {monthDate:MMMM yyyy} REPORT".ToUpperInvariant();
        }
    }

    public decimal? TotalSales { get => _totalSales; private set { _totalSales = value; RaisePropertyChanged(); } }
    public decimal? AvgSalesPerDay { get => _avgSalesPerDay; private set { _avgSalesPerDay = value; RaisePropertyChanged(); } }
    public decimal? TotalPayouts { get => _totalPayouts; private set { _totalPayouts = value; RaisePropertyChanged(); } }
    public decimal? AvgPayoutsPerDay { get => _avgPayoutsPerDay; private set { _avgPayoutsPerDay = value; RaisePropertyChanged(); } }
    public decimal? GrossProfits { get => _grossProfits; private set { _grossProfits = value; RaisePropertyChanged(); } }
    public decimal? AvgGrossPerDay { get => _avgGrossPerDay; private set { _avgGrossPerDay = value; RaisePropertyChanged(); } }
    public decimal? Shorts { get => _shorts; private set { _shorts = value; RaisePropertyChanged(); } }
    public decimal? MomoCharges { get => _momoCharges; private set { _momoCharges = value; RaisePropertyChanged(); } }
    public decimal? ShortsAndMomo { get => _shortsAndMomo; private set { _shortsAndMomo = value; RaisePropertyChanged(); } }
    public decimal? MoneyDepositedPhone { get => _moneyDepositedPhone; private set { _moneyDepositedPhone = value; RaisePropertyChanged(); } }
    public decimal? ExpensesWeekly { get => _expensesWeekly; private set { _expensesWeekly = value; RaisePropertyChanged(); } }
    public decimal? Savings { get => _savings; private set { _savings = value; RaisePropertyChanged(); } }
    public decimal? NetProfits { get => _netProfits; private set { _netProfits = value; RaisePropertyChanged(); } }
    public decimal? Missing { get => _missing; private set { _missing = value; RaisePropertyChanged(); } }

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
        if (DepartmentId == 0)
        {
            Rows.Clear();
            TotalSales = null;
            AvgSalesPerDay = null;
            TotalPayouts = null;
            AvgPayoutsPerDay = null;
            GrossProfits = null;
            AvgGrossPerDay = null;
            Shorts = null;
            MomoCharges = null;
            ShortsAndMomo = null;
            MoneyDepositedPhone = null;
            ExpensesWeekly = null;
            Savings = null;
            NetProfits = null;
            Missing = null;
            RaisePropertyChanged(nameof(ReportTitle));
            return;
        }

        var monthDate = DateOnly.FromDateTime(Month.DateTime);
        var start = new DateOnly(monthDate.Year, monthDate.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        var unified = _db.ListDepartmentShiftEntries(DepartmentId, start, end);
        var entries = unified.Select(MapToLegacyShiftEntry).ToList();
        var dayAdjustments = BuildLegacyDayAdjustments(unified);
        var daily = BakeryReportCalculator.BuildDailyTotals(start, end, entries, dayAdjustments);

        var week1Start = start;
        var week2Start = start.AddDays(7);
        var week3Start = start.AddDays(14);
        var week4Start = start.AddDays(21);

        var (m1, e1) = _adjustments.GetWeekAdjustments(DepartmentId, week1Start);
        var (m2, e2) = _adjustments.GetWeekAdjustments(DepartmentId, week2Start);
        var (m3, e3) = _adjustments.GetWeekAdjustments(DepartmentId, week3Start);
        var (m4, e4) = _adjustments.GetWeekAdjustments(DepartmentId, week4Start);

        var weeks = new List<BakeryWeekReport>
        {
            BakeryReportCalculator.Week(week1Start, Min(end, week1Start.AddDays(6)), daily, m1, e1),
            BakeryReportCalculator.Week(week2Start, Min(end, week2Start.AddDays(6)), daily, m2, e2),
            BakeryReportCalculator.Week(week3Start, Min(end, week3Start.AddDays(6)), daily, m3, e3),
            BakeryReportCalculator.Week(week4Start, end, daily, m4, e4),
        };

        var (rent, payroll) = _adjustments.GetMonthAdjustments(DepartmentId, start.Year, start.Month);
        Rent = rent;
        Payroll = payroll;
        IsLocked = _adjustments.HasMonthAdjustments(DepartmentId, start.Year, start.Month);
        if (loadInputsFromDb)
        {
            RentText = FormatMoney(rent);
            PayrollText = FormatMoney(payroll);
        }

        var report = BakeryReportCalculator.Month(start.Year, start.Month, weeks, Rent, Payroll);

        TotalSales = report.TotalSales;
        AvgSalesPerDay = report.AvgSalesPerDay;
        TotalPayouts = report.TotalPayouts;
        AvgPayoutsPerDay = report.AvgPayoutsPerDay;
        GrossProfits = report.GrossProfits;
        AvgGrossPerDay = report.AvgGrossPerDay;
        Shorts = report.Shorts;
        MomoCharges = report.MomoCharges;
        ShortsAndMomo = report.ShortsAndMomo;
        MoneyDepositedPhone = report.MoneyDepositedPhone;
        ExpensesWeekly = report.ExpensesWeekly;
        Savings = report.Savings;
        NetProfits = report.NetProfits;
        Missing = report.Missing;
        RaisePropertyChanged(nameof(ReportTitle));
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

        Rows.Clear();
        Rows.Add(new BakeryWeekBlockRow { Label = "TOTAL SALES", Value = report.TotalSales });
        Rows.Add(new BakeryWeekBlockRow { Label = "AVG SALES/DAY", Value = report.AvgSalesPerDay });
        Rows.Add(new BakeryWeekBlockRow { Label = "TOTAL PAYOUTS/DAILY", Value = report.TotalPayouts });
        Rows.Add(new BakeryWeekBlockRow { Label = "AVG PAYOUTS/DAY", Value = report.AvgPayoutsPerDay });
        Rows.Add(new BakeryWeekBlockRow { Label = "GROSS PROFITS", Value = report.GrossProfits });
        Rows.Add(new BakeryWeekBlockRow { Label = "AVG GROSS/DAY", Value = report.AvgGrossPerDay });
        Rows.Add(new BakeryWeekBlockRow { Label = "SHORTS", Value = report.Shorts });
        Rows.Add(new BakeryWeekBlockRow { Label = "MOMO CHARGES", Value = report.MomoCharges });
        Rows.Add(new BakeryWeekBlockRow { Label = "TOTAL (SHORT+MOMO)", Value = report.ShortsAndMomo });
        Rows.Add(new BakeryWeekBlockRow { Label = "MONEY DEPOSITED PHONE", Value = report.MoneyDepositedPhone });
        Rows.Add(new BakeryWeekBlockRow { Label = "EXPENSES/WEEKLY", Value = report.ExpensesWeekly });
        Rows.Add(new BakeryWeekBlockRow { Label = "SAVINGS", Value = report.Savings });
        Rows.Add(new BakeryWeekBlockRow { Label = "RENT", Value = report.Rent });
        Rows.Add(new BakeryWeekBlockRow { Label = "PAYROLL", Value = report.Payroll });
        Rows.Add(new BakeryWeekBlockRow { Label = "NET PROFITS", Value = report.NetProfits });
        Rows.Add(new BakeryWeekBlockRow { Label = "MISSING", Value = report.Missing });
        Rows.Add(new BakeryWeekBlockRow { Label = "VISA TOTAL", Value = report.VisaTotal });
    }

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;

    private static ShiftEntry MapToLegacyShiftEntry(DepartmentShiftEntry e) =>
        new()
        {
            Department = Department.Bakery,
            Date = e.Date,
            Shift = e.ShiftIndex == 0 ? ShiftType.AM : ShiftType.PM,
            Sales = e.Sales,
            Payouts = e.Payouts,
            Opening = e.Opening,
            Over = e.Over,
            Short = e.Short,
            Deposits = e.Deposits,
            Coffee = 0m,
            Delivery = e.Delivery,
            Visa = e.Visa,
            VisaEquity = e.VisaEquity,
            VisaBpr = e.VisaBpr,
            Equity = e.Equity,
            Bpr = e.Bpr,
            ImBank = e.ImBank,
            VubaVubaNetReceived = e.VubaVubaNetReceived,
            AmafiInkoko = e.AmafiInkoko,
            Expenses = e.Expenses,
            ExtraIncome = e.ExtraIncome,
            Stuff = e.Stuff,
            Inhouse = e.Inhouse,
            Meaning = 0m,
        };

    private static IReadOnlyList<DayAdjustment> BuildLegacyDayAdjustments(IEnumerable<DepartmentShiftEntry> entries)
    {
        return entries
            .GroupBy(e => e.Date)
            .Select(g =>
            {
                var first = g.OrderBy(x => x.ShiftIndex).First();
                return new DayAdjustment
                {
                    Department = Department.Bakery,
                    Date = first.Date,
                    Expenses = first.Expenses,
                    ExtraIncome = first.ExtraIncome,
                    Stuff = first.Stuff,
                    Inhouse = first.Inhouse,
                    Meaning = first.Meaning,
                };
            })
            .ToList();
    }

    private void SaveAdjustments()
    {
        if (IsLocked)
        {
            return;
        }

        var monthDate = DateOnly.FromDateTime(Month.DateTime);
        if (TryParseMoney(RentText, out var rent)) Rent = rent;
        if (TryParseMoney(PayrollText, out var payroll)) Payroll = payroll;
        ConfirmDialogService.ConfirmSave(() =>
        {
            _adjustments.UpsertMonthAdjustments(DepartmentId, monthDate.Year, monthDate.Month, Rent, Payroll);
            IsLocked = true;
            RentText = FormatMoney(Rent);
            PayrollText = FormatMoney(Payroll);
            Refresh(loadInputsFromDb: false);
        });
    }

    private void Unlock()
    {
        var monthDate = DateOnly.FromDateTime(Month.DateTime);
        if (!_adjustments.HasMonthAdjustments(DepartmentId, monthDate.Year, monthDate.Month))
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
        var title = $"LedgrFlow • Bakery • {monthDate:yyyy-MM}";
        var lines = Rows.Select(r => $"{r.Label}: {r.Value:n0}").ToList();

        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
        var path = WeeklyPdfExporter.GetDefaultMonthlyOutputPath(companyName, "Bakery", monthDate.Year, monthDate.Month);
        SimplePdf.WriteReport(path, title, lines);
        LastExportPath = path;
    }

    private static string FormatMoney(decimal value) => value.ToString("0", CultureInfo.InvariantCulture);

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
