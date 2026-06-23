using System.Collections.ObjectModel;
using SalesDashboard.Storage;
using System.Globalization;

namespace SalesDashboard.Avalonia;

public sealed class BakeryIncomeExpensesSheetViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private long _departmentId;
    private DateTimeOffset _date = DateTimeOffset.Now;
    private string _note = "";

    public BakeryIncomeExpensesSheetViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
    {
        _db = db;
        _adjustments = adjustments;
        Weeks = new ObservableCollection<BakeryWeekIncomeExpensesRow>();
        RefreshCommand = new SimpleCommand(Refresh);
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

    public DateTimeOffset Date
    {
        get => _date;
        set
        {
            if (_date.Date == value.Date) return;
            _date = value;
            RaisePropertyChanged();
            Refresh();
        }
    }

    public ObservableCollection<BakeryWeekIncomeExpensesRow> Weeks { get; }
    public SimpleCommand RefreshCommand { get; }

    public decimal TotalIncome => Weeks.Sum(w => w.Income);
    public decimal TotalExpenses => Weeks.Sum(w => w.Expenses);
    public decimal TotalProfit => Weeks.Sum(w => w.Profit);
    public decimal TotalMoney => Weeks.Sum(w => w.AllMoney);
    public double ChartMaxValue { get; private set; }
    public double ChartHeight { get; } = 96;
    public double ChartWidth { get; } = 420;

    public IReadOnlyList<double> IncomeSeries => Weeks.Select(w => (double)w.Income).ToArray();
    public IReadOnlyList<double> ExpensesSeries => Weeks.Select(w => (double)w.Expenses).ToArray();
    public IReadOnlyList<double> ProfitSeries => Weeks.Select(w => (double)w.Profit).ToArray();

    public string Note
    {
        get => _note;
        private set { _note = value; RaisePropertyChanged(); }
    }

    public string MonthTitle
    {
        get
        {
            var d = DateOnly.FromDateTime(Date.DateTime);
            return $"{d:MMMM yyyy}";
        }
    }

    public void Refresh()
    {
        Weeks.Clear();
        RaiseTotalsChanged();
        RaisePropertyChanged(nameof(ChartMaxValue));
        RaisePropertyChanged(nameof(IncomeSeries));
        RaisePropertyChanged(nameof(ExpensesSeries));
        RaisePropertyChanged(nameof(ProfitSeries));

        if (DepartmentId == 0) return;

        var anyDay = DateOnly.FromDateTime(Date.DateTime);
        var monthStart = new DateOnly(anyDay.Year, anyDay.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var entries = _db.ListDepartmentShiftEntries(DepartmentId, monthStart, monthEnd);
        var byDate = entries
            .GroupBy(e => e.Date)
            .ToDictionary(g => g.Key, g => g.ToList());

        var weekBuckets = new Dictionary<DateOnly, List<DayAgg>>();
        for (var d = monthStart; d <= monthEnd; d = d.AddDays(1))
        {
            byDate.TryGetValue(d, out var dayEntries);
            dayEntries ??= new List<SalesDashboard.Core.Domain.DepartmentShiftEntry>();
            var first = dayEntries.FirstOrDefault();

            decimal Sum(Func<SalesDashboard.Core.Domain.DepartmentShiftEntry, decimal> f) => dayEntries.Sum(f);
            decimal SumN(Func<SalesDashboard.Core.Domain.DepartmentShiftEntry, decimal?> f) => dayEntries.Sum(x => f(x) ?? 0m);

            var agg = new DayAgg
            {
                Date = d,
                DailySales = Sum(x => x.Sales),
                Payouts = Sum(x => x.Payouts),
                Over = Sum(x => x.Over),
                Short = Sum(x => x.Short),
                Deposits = Sum(x => x.Deposits),
                Coffee = 0m,
                Visa = Sum(x => x.Visa) + SumN(x => x.VisaEquity) + SumN(x => x.VisaBpr),
                Equity = SumN(x => x.Equity),
                Bpr = SumN(x => x.Bpr),
                Expenses = first?.Expenses ?? 0m,
                ExtraIncome = first?.ExtraIncome ?? 0m,
                Inhouse = first?.Inhouse ?? 0m,
            };

            var weekStart = SnapToMonday(d);
            if (!weekBuckets.TryGetValue(weekStart, out var bucket))
            {
                bucket = new List<DayAgg>();
                weekBuckets[weekStart] = bucket;
            }
            bucket.Add(agg);
        }

        var orderedWeekStarts = weekBuckets.Keys.OrderBy(x => x).ToList();
        var weekIndex = 1;
        foreach (var weekStart in orderedWeekStarts)
        {
            var days = weekBuckets[weekStart];
            var weekEnd = weekStart.AddDays(6);

            var (momoCharges, _) = _adjustments.GetWeekAdjustments(DepartmentId, weekStart);

            var dailySales = days.Sum(x => x.DailySales);
            var payouts = days.Sum(x => x.Payouts);
            var over = days.Sum(x => x.Over);
            var shorts = days.Sum(x => x.Short);
            var deposits = days.Sum(x => x.Deposits);
            var coffee = 0m;
            var expenses = days.Sum(x => x.Expenses);
            var extraIncome = days.Sum(x => x.ExtraIncome);
            var inhouse = days.Sum(x => x.Inhouse);
            var visa = days.Sum(x => x.Visa);
            var equity = days.Sum(x => x.Equity);
            var bpr = days.Sum(x => x.Bpr);

            // Match the app's weekly summary math (based on the Excel BAKERY sheet):
            // income = sales + over + inhouse + extra_income - coffee
            var income = dailySales + over + inhouse + extraIncome - coffee;
            var allMoney = deposits + visa + equity + bpr;

            Weeks.Add(new BakeryWeekIncomeExpensesRow
            {
                WeekIndex = weekIndex,
                WeekStart = weekStart,
                WeekEnd = weekEnd,
                Income = income,
                Expenses = expenses,
                Profit = income - expenses,
                AllMoney = allMoney,
                MomoCharges = momoCharges,
                TotalPayouts = payouts + shorts + momoCharges,
            });

            weekIndex++;
        }

        UpdateChartBars();
        Note = "Tip: Weekly ranges are Monday → Sunday (matches the app's weekly report).";
        RaisePropertyChanged(nameof(MonthTitle));
        RaiseTotalsChanged();
        RaisePropertyChanged(nameof(IncomeSeries));
        RaisePropertyChanged(nameof(ExpensesSeries));
        RaisePropertyChanged(nameof(ProfitSeries));
    }

    private void UpdateChartBars()
    {
        ChartMaxValue = Weeks.Count == 0
            ? 0
            : (double)Weeks.Max(w => Math.Max(Math.Max(w.Income, w.Expenses), Math.Abs(w.Profit)));
        RaisePropertyChanged(nameof(ChartMaxValue));

        var max = ChartMaxValue <= 0 ? 1 : ChartMaxValue;
        foreach (var w in Weeks)
        {
            w.IncomeBarHeight = (w.Income <= 0m) ? 0 : (double)w.Income / max * ChartHeight;
            w.ExpensesBarHeight = (w.Expenses <= 0m) ? 0 : (double)w.Expenses / max * ChartHeight;
            w.ProfitBarHeight = (w.Profit == 0m) ? 0 : (double)Math.Abs(w.Profit) / max * ChartHeight;
            w.IsProfitNegative = w.Profit < 0m;
        }
    }

    private void RaiseTotalsChanged()
    {
        RaisePropertyChanged(nameof(TotalIncome));
        RaisePropertyChanged(nameof(TotalExpenses));
        RaisePropertyChanged(nameof(TotalProfit));
        RaisePropertyChanged(nameof(TotalMoney));
    }

    private static DateOnly SnapToMonday(DateOnly date)
    {
        var diff = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        return date.AddDays(-diff);
    }

    public static string FormatMoney(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private sealed class DayAgg
    {
        public DateOnly Date { get; init; }
        public decimal DailySales { get; init; }
        public decimal Payouts { get; init; }
        public decimal Over { get; init; }
        public decimal Short { get; init; }
        public decimal Deposits { get; init; }
        public decimal Coffee { get; init; }
        public decimal Visa { get; init; }
        public decimal Equity { get; init; }
        public decimal Bpr { get; init; }
        public decimal Expenses { get; init; }
        public decimal ExtraIncome { get; init; }
        public decimal Inhouse { get; init; }
    }
}

public sealed class BakeryWeekIncomeExpensesRow : NotifyBase
{
    public int WeekIndex { get; init; }
    public DateOnly WeekStart { get; init; }
    public DateOnly WeekEnd { get; init; }
    public decimal Income { get; init; }
    public decimal Expenses { get; init; }
    public decimal Profit { get; init; }
    public decimal AllMoney { get; init; }
    public decimal MomoCharges { get; init; }
    public decimal TotalPayouts { get; init; }
    public string PeriodLabel => $"WEEK {WeekIndex}";
    public string RangeLabel => $"{WeekStart:dd-MMM} → {WeekEnd:dd-MMM}";

    private double _incomeBarHeight;
    public double IncomeBarHeight { get => _incomeBarHeight; set { _incomeBarHeight = value; RaisePropertyChanged(); } }

    private double _expensesBarHeight;
    public double ExpensesBarHeight { get => _expensesBarHeight; set { _expensesBarHeight = value; RaisePropertyChanged(); } }

    private double _profitBarHeight;
    public double ProfitBarHeight { get => _profitBarHeight; set { _profitBarHeight = value; RaisePropertyChanged(); } }

    private bool _isProfitNegative;
    public bool IsProfitNegative { get => _isProfitNegative; set { _isProfitNegative = value; RaisePropertyChanged(); } }
}
