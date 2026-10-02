using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;
using System.Linq;
using System.Globalization;

namespace SalesDashboard.Avalonia;

// Represents a bank or Cash option in the rent/payroll source dropdown.
// Id = 0 means Cash; Id > 0 means a specific bank.
public sealed class MonthSourceOption
{
    public long Id { get; init; }
    public string Name { get; init; } = "";
    public override string ToString() => Name;
}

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
    private MonthSourceOption? _rentSource;
    private MonthSourceOption? _payrollSource;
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
    private WeeklySummaryViewModel _summary = new();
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
    public string ActiveDepartmentNameForExport { get; set; } = "Bakery";

    public WeeklySummaryViewModel Summary
    {
        get => _summary;
        private set { _summary = value; RaisePropertyChanged(); }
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

        var (rent, payroll, rentSourceId, payrollSourceId) = _adjustments.GetMonthAdjustments(DepartmentId, start.Year, start.Month);
        Rent = rent;
        Payroll = payroll;
        IsLocked = _adjustments.HasMonthAdjustments(DepartmentId, start.Year, start.Month);

        // Rebuild source options from current banks
        var allBanks = _db.ListBanks(DepartmentId).Where(b => b.Id != 0 && b.Active).ToList();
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

        // Month summary aligned with the Weekly summary formulas (dynamic banks).
        // The legacy BakeryReportCalculator.Month does not reflect the new bank/inhouse behavior.
        var bankTotals = BuildMonthBankTotals(start, end);
        var banks = _db.ListBanks(DepartmentId).Where(b => b.Id != 0).ToList();
        var totalVisa = bankTotals.Values.Sum();

        decimal dailySales = 0m, payouts = 0m, over = 0m, shorts = 0m, deposited = 0m, vuba = 0m, percentagesOut = 0m;
        decimal expenses = 0m, extraIncome = 0m, inhouse = 0m, dailyCharges = 0m;
        var nonZeroSalesDays = 0;
        var nonZeroPayoutDays = 0;

        for (var d = start; d <= end; d = d.AddDays(1))
        {
            var dayEntries = unified.Where(x => x.Date == d).OrderBy(x => x.ShiftIndex).ToList();
            if (dayEntries.Count == 0) continue;

            var daySales = dayEntries.Sum(x => x.Sales);
            var dayPayouts = dayEntries.Sum(x => x.Payouts);
            dailySales += daySales;
            payouts += dayPayouts;
            over += dayEntries.Sum(x => x.Over);
            shorts += dayEntries.Sum(x => x.Short);
            percentagesOut += dayEntries.Sum(x => x.PercentagesOut);
            deposited += dayEntries.Sum(x => x.Deposits);
            vuba += dayEntries.Sum(x => x.VubaVubaNetReceived ?? 0m);

            var first = dayEntries[0];
            expenses += first.Expenses;
            extraIncome += first.ExtraIncome;
            inhouse += first.Inhouse;
            dailyCharges += first.DepositsMomo;

            if (daySales != 0m) nonZeroSalesDays++;
            if (dayPayouts != 0m) nonZeroPayoutDays++;
        }

        // Monthly should include all weekly MoMo saved within the month, regardless of what start day
        // the user picked in the Weekly tab.
        var momoChargesTotal = _adjustments.ListWeekAdjustments(DepartmentId, start, end).Sum(x => x.momoCharges);
        var weekExpensesAdjustTotal = _adjustments.ListWeekAdjustments(DepartmentId, start, end).Sum(x => x.expensesWeekly);
        // Monthly summary uses the same semantics as the Weekly summary:
        // - ExpensesWeekly is the Daily-tab total expenses
        // - Shorts / MoMo / PercentagesOut are "red" items
        // - VubaVubaNetReceived is partner net received
        var totalSales = dailySales + over + extraIncome;
        var totalPayouts = payouts + shorts + percentagesOut + dailyCharges;
        var grossProfits = totalSales - totalPayouts;
        var expensesWeeklyCombined = expenses + weekExpensesAdjustTotal + momoChargesTotal;
        var savings = deposited + vuba - dailyCharges - expensesWeeklyCombined;
        var netProfits = totalVisa + inhouse + savings;
        var missing = grossProfits - expensesWeeklyCombined - netProfits;

        var salesDays = Math.Max(1, nonZeroSalesDays);
        var payoutDays = Math.Max(1, nonZeroPayoutDays);
        var grossDays = payoutDays;

        TotalSales = totalSales;
        AvgSalesPerDay = totalSales / salesDays;
        TotalPayouts = totalPayouts;
        AvgPayoutsPerDay = totalPayouts / payoutDays;
        GrossProfits = grossProfits;
        AvgGrossPerDay = grossProfits / grossDays;
        Shorts = shorts;
        MomoCharges = momoChargesTotal;
        ShortsAndMomo = shorts + momoChargesTotal + percentagesOut;
        MoneyDepositedPhone = deposited;
        ExpensesWeekly = expensesWeeklyCombined;
        Savings = savings;
        NetProfits = netProfits;
        Missing = missing;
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

        var bankLines = banks
            .Where(b => b.Active && b.Id != 0)
            .Select(b =>
            {
                var bankValue = bankTotals.GetValueOrDefault(b.Id);
                // Subtract rent/payroll from this bank if it was selected as source
                if (RentSource?.Id == b.Id) bankValue -= Rent;
                if (PayrollSource?.Id == b.Id) bankValue -= Payroll;
                return new WeeklySummaryLine
                {
                    Label = b.Name.ToUpperInvariant(),
                    Value = bankValue,
                    Background = "#2E6B3E",
                    Foreground = "#101010",
                };
            })
            .ToList();

        // If rent/payroll source is Cash, subtract from savings
        var rentFromCash = (RentSource?.Id ?? 0) == 0 ? Rent : 0m;
        var payrollFromCash = (PayrollSource?.Id ?? 0) == 0 ? Payroll : 0m;
        var savingsAfterRentPayroll = savings - rentFromCash - payrollFromCash;
        var realNet = netProfits - Rent - Payroll;

        Summary = new WeeklySummaryViewModel
        {
            Title = $"{ActiveDepartmentNameForExport} • {monthDate:MMMM yyyy} • Summary".ToUpperInvariant(),
            TotalSales = totalSales,
            AvgSalesPerDay = totalSales / salesDays,
            TotalPayouts = totalPayouts,
            AvgPayoutsPerDay = totalPayouts / payoutDays,
            GrossProfits = grossProfits,
            AvgGrossPerDay = grossProfits / grossDays,
            Shorts = shorts,
            PercentagesOut = percentagesOut,
            MomoCharges = momoChargesTotal,
            TotalShortsAndMomo = shorts + percentagesOut,
            MoneyDepositedPhone = deposited,
            BankLines = bankLines,
            VubaVuba = vuba,
            Inhouse = inhouse,
            ExtraIncome = extraIncome,
            ExpensesWeekly = expensesWeeklyCombined,
            Savings = savings,
            NetProfits = netProfits,
            Rent = Rent,
            Payroll = Payroll,
            RealNet = realNet,
            Missing = missing,
        };

        Rows.Clear();
        foreach (var line in Summary.Lines)
        {
            Rows.Add(new BakeryWeekBlockRow
            {
                Label = line.Label,
                Value = line.Value,
                Average = line.Average,
                Background = line.Background,
                Foreground = line.Foreground,
            });
        }
    }

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;

    private Dictionary<long, decimal> BuildMonthBankTotals(DateOnly start, DateOnly end)
    {
        var totals = new Dictionary<long, decimal>();
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            foreach (var p in _db.ListShiftBankPayments(DepartmentId, d, 0))
            {
                totals[p.BankId] = totals.GetValueOrDefault(p.BankId) + p.Amount;
            }
            foreach (var p in _db.ListShiftBankPayments(DepartmentId, d, 1))
            {
                totals[p.BankId] = totals.GetValueOrDefault(p.BankId) + p.Amount;
            }
        }
        return totals;
    }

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
        if (IsLocked) return;

        var monthDate = DateOnly.FromDateTime(Month.DateTime);
        if (TryParseMoney(RentText, out var rent)) Rent = rent;
        if (TryParseMoney(PayrollText, out var payroll)) Payroll = payroll;
        ConfirmDialogService.ConfirmSave(() =>
        {
            var rentSourceId = RentSource?.Id ?? 0L;
            var payrollSourceId = PayrollSource?.Id ?? 0L;
            _adjustments.UpsertMonthAdjustments(DepartmentId, monthDate.Year, monthDate.Month, Rent, Payroll, rentSourceId, payrollSourceId);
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
        var deptName = string.IsNullOrWhiteSpace(ActiveDepartmentNameForExport) ? "Bakery" : ActiveDepartmentNameForExport;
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
