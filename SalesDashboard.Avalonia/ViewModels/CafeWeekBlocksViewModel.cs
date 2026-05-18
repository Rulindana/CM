using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class CafeWeekBlockViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private readonly IReadOnlyList<CafeDayTotals> _daily;
    private readonly IReadOnlyList<ShiftEntry> _entries;
    private decimal _momoCharges;
    private decimal _expensesWeekly;

    public CafeWeekBlockViewModel(
        SqliteAppDb db,
        ReportAdjustmentsDb adjustments,
        IReadOnlyList<CafeDayTotals> daily,
        IReadOnlyList<ShiftEntry> entries,
        DateOnly start,
        DateOnly end)
    {
        _db = db;
        _adjustments = adjustments;
        _daily = daily;
        _entries = entries;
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
        var (momo, expenses) = _adjustments.GetCafeWeekAdjustments(Start);
        MomoCharges = momo;
        ExpensesWeekly = expenses;

        Rows.Clear();

        var daily = _daily.Where(d => d.Date >= Start && d.Date <= End).ToList();
        var entries = _entries.Where(e => e.Date >= Start && e.Date <= End).ToList();

        var dailySales = daily.Sum(d => d.DailySales);
        var over = daily.Sum(d => d.Over);
        var payouts = daily.Sum(d => d.DailyPayouts);
        var shorts = daily.Sum(d => d.Short);
        var vubaVubaNet = daily.Sum(d => d.VubaVubaNet);
        var percentagesOut = vubaVubaNet == 0m ? 0m : (vubaVubaNet * 18m / 82m);
        var extraIncome = daily.Sum(d => d.ExtraIncome);
        var inhouse = daily.Sum(d => d.Inhouse);
        var visaBk = entries.Sum(e => e.Visa);
        var visaBpr = entries.Sum(e => e.Bpr ?? 0m);
        var visaEquity = entries.Sum(e => e.Equity ?? 0m);

        // Match Excel + CafeWeeklyTableViewModel intent:
        // deposited includes extra income, and savings considers vuba vuba net.
        var moneyDepositedPhone = daily.Sum(d => d.Deposited) + extraIncome;
        var expensesWeekly = daily.Sum(d => d.Expenses);
        var totalSales = dailySales + over + inhouse + extraIncome;
        var totalPayouts = payouts + shorts + MomoCharges + percentagesOut;
        var grossProfits = totalSales - totalPayouts;
        var savings = moneyDepositedPhone + vubaVubaNet - expensesWeekly - MomoCharges;
        var netProfits = savings;
        var missing = grossProfits - netProfits - expensesWeekly;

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

        Rows.Add(Line("SHORT", shorts, null, "#8B1C2A", "#E7EDF6"));
        Rows.Add(Line("PERCENTAGES OUT", percentagesOut, null, "#8B1C2A", "#E7EDF6"));
        Rows.Add(Line("MOMO CHARGES", MomoCharges, null, "#8B1C2A", "#E7EDF6"));
        Rows.Add(Line("TOTAL", shorts + MomoCharges + percentagesOut, null, "#8B1C2A", "#E7EDF6"));

        Rows.Add(Line("VISA BK", visaBk, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("VISA BPR", visaBpr, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("VISA EQUITY", visaEquity, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("VUBA VUBA", vubaVubaNet, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("INHOUSE STAFF", inhouse, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("MONEY RECEIVED TO CODE", moneyDepositedPhone, null, "#2E6B3E", "#101010"));
        Rows.Add(Line("EXTRA INCOME", extraIncome, null, "#2E6B3E", "#101010"));

        Rows.Add(Line("EXPENSES/ WEEKLY", expensesWeekly, null, "#8B1C2A", "#E7EDF6"));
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
    public CafeWeekBlocksViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var entries = db.ListShiftEntries(Department.Cafe, monthStart, monthEnd);
        var dayAdjustments = db.ListDayAdjustments(Department.Cafe, monthStart, monthEnd);
        var daily = CafeReportCalculator.BuildDailyTotals(monthStart, monthEnd, entries, dayAdjustments);

        Week1 = new CafeWeekBlockViewModel(db, adjustments, daily, entries, monthStart, monthStart.AddDays(6));
        Week2 = new CafeWeekBlockViewModel(db, adjustments, daily, entries, monthStart.AddDays(7), monthStart.AddDays(13));
        Week3 = new CafeWeekBlockViewModel(db, adjustments, daily, entries, monthStart.AddDays(14), monthStart.AddDays(20));
        Week4 = new CafeWeekBlockViewModel(db, adjustments, daily, entries, monthStart.AddDays(21), monthEnd);
    }

    public CafeWeekBlockViewModel Week1 { get; }
    public CafeWeekBlockViewModel Week2 { get; }
    public CafeWeekBlockViewModel Week3 { get; }
    public CafeWeekBlockViewModel Week4 { get; }
}
