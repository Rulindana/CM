using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class CafeWeekBlockViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private decimal _momoCharges;
    private decimal _expensesWeekly;

    public CafeWeekBlockViewModel(
        SqliteAppDb db,
        ReportAdjustmentsDb adjustments,
        DateOnly start,
        DateOnly end)
    {
        _db = db;
        _adjustments = adjustments;
        Start = start;
        End = end;
        WeekIndex = ((start.Day - 1) / 7) + 1;
        Rows = new ObservableCollection<BakeryWeekBlockRow>();
        SaveAdjustmentsCommand = new SimpleCommand(SaveAdjustments);
        RefreshCommand = new SimpleCommand(Refresh);
        Refresh();
    }

    public DateOnly Start { get; }
    public DateOnly End { get; }
    public int WeekIndex { get; }
    public string Title => $"CAFE WEEK {WeekIndex}";

    public decimal MomoCharges
    {
        get => _momoCharges;
        set { _momoCharges = value; RaisePropertyChanged(); }
    }

    public decimal ExpensesWeekly
    {
        get => _expensesWeekly;
        set { _expensesWeekly = value; RaisePropertyChanged(); }
    }

    public ObservableCollection<BakeryWeekBlockRow> Rows { get; }
    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SaveAdjustmentsCommand { get; }

    public void Refresh()
    {
        var monthStart = new DateOnly(Start.Year, Start.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var entries = _db.ListShiftEntries(Department.Cafe, monthStart, monthEnd);
        var dayAdjustments = _db.ListDayAdjustments(Department.Cafe, monthStart, monthEnd);
        var daily = CafeReportCalculator.BuildDailyTotals(monthStart, monthEnd, entries, dayAdjustments);
        var (momo, expenses) = _adjustments.GetCafeWeekAdjustments(Start);
        MomoCharges = momo;
        ExpensesWeekly = expenses;

        Rows.Clear();

        var report = CafeReportCalculator.Week(Start, End, daily, MomoCharges, ExpensesWeekly);

        var weekEntries = entries.Where(e => e.Date >= Start && e.Date <= End).ToList();
        var visaBk = weekEntries.Sum(e => e.Visa);
        var visaBpr = weekEntries.Sum(e => e.Bpr ?? 0m);
        var visaEquity = weekEntries.Sum(e => e.Equity ?? 0m);
        var totalVisa = visaBk + visaBpr + visaEquity;
        var totalSales = report.TotalSales;
        var totalPayouts = report.TotalPayouts;
        var grossProfits = report.GrossProfits;
        var savings = report.Savings;
        var netProfits = report.NetProfits;
        var missing = report.Missing;

        static int CountNonZeroDays(IEnumerable<CafeDayTotals> days, Func<CafeDayTotals, decimal> selector)
            => Math.Max(1, days.Count(d => selector(d) != 0m));

        var salesDays = CountNonZeroDays(daily, d => d.DailySales);
        var payoutDays = CountNonZeroDays(daily, d => d.DailyPayouts);
        var grossDays = payoutDays;

        BakeryWeekBlockRow Line(string label, decimal value, decimal? average, string background, string foreground)
            => new() { Label = label, Value = value, Average = average, Background = background, Foreground = foreground };

        Rows.Add(Line("TOTAL SALES", totalSales, totalSales / salesDays, "#2E6B3E", "#101010"));
        Rows.Add(Line("TOTAL PAYOUTS/ DAILY", totalPayouts, totalPayouts / payoutDays, "#C49A2F", "#101010"));
        Rows.Add(Line("GROSS PROFITS", grossProfits, grossProfits / grossDays, "#1D4B8F", "#E7EDF6"));

        Rows.Add(Line("SHORT", report.Shorts, null, "#8B1C2A", "#E7EDF6"));
        Rows.Add(Line("PERCENTAGES OUT", report.PercentagesOut, null, "#8B1C2A", "#E7EDF6"));
        Rows.Add(Line("ADVANCE", MomoCharges, null, "#8B1C2A", "#E7EDF6"));
        Rows.Add(Line("TOTAL", report.TotalShortsAndMomo, null, "#8B1C2A", "#E7EDF6"));

        Rows.Add(Line("VISA BK", visaBk, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("VISA BPR", visaBpr, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("VISA EQUITY", visaEquity, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("VUBA VUBA", report.VubaVubaNet, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("INHOUSE STAFF", report.Inhouse, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("MONEY RECEIVED TO CODE", report.MoneyDepositedPhone, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("EXTRA INCOME", report.ExtraIncome, null, "#2E6B3E", "#101010"));

        Rows.Add(Line("EXPENSES/ WEEKLY", report.ExpensesWeekly, null, "#8B1C2A", "#E7EDF6"));
        Rows.Add(Line("SAVINGS", savings, null, "#E0B84E", "#101010"));
        Rows.Add(Line("NET PROFITS", netProfits, null, "#1D4B8F", "#E7EDF6"));
        Rows.Add(Line("MISSING", missing, null, "#E0B84E", "#101010"));
    }

    private void SaveAdjustments()
    {
        _adjustments.UpsertCafeWeekAdjustments(Start, MomoCharges, ExpensesWeekly);
        Refresh();
    }
}

public sealed class CafeWeekBlocksViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;

    public CafeWeekBlocksViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
    {
        _db = db;
        _adjustments = adjustments;
        Refresh();
    }

    public CafeWeekBlockViewModel Week1 { get; private set; } = null!;
    public CafeWeekBlockViewModel Week2 { get; private set; } = null!;
    public CafeWeekBlockViewModel Week3 { get; private set; } = null!;
    public CafeWeekBlockViewModel Week4 { get; private set; } = null!;

    public void Refresh()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        Week1 = new CafeWeekBlockViewModel(_db, _adjustments, monthStart, monthStart.AddDays(6));
        Week2 = new CafeWeekBlockViewModel(_db, _adjustments, monthStart.AddDays(7), monthStart.AddDays(13));
        Week3 = new CafeWeekBlockViewModel(_db, _adjustments, monthStart.AddDays(14), monthStart.AddDays(20));
        Week4 = new CafeWeekBlockViewModel(_db, _adjustments, monthStart.AddDays(21), monthEnd);
        RaisePropertyChanged(nameof(Week1));
        RaisePropertyChanged(nameof(Week2));
        RaisePropertyChanged(nameof(Week3));
        RaisePropertyChanged(nameof(Week4));
    }
}
