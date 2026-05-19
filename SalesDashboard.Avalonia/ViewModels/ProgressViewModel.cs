using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;
using System;

namespace SalesDashboard.Avalonia;

public enum ProgressPeriod
{
    Weekly = 1,
    Monthly = 2,
    Yearly = 3,
}

public enum ProgressMetric
{
    Sales = 1,
    GrossProfits = 2,
    NetProfits = 3,
}

public sealed record ProgressPoint(string Label, decimal Value);

public sealed class ProgressViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private readonly ObservableCollection<DepartmentDefinition> _departments = new();
    private DepartmentDefinition? _selectedDepartment;
    private ProgressPeriod _period = ProgressPeriod.Weekly;
    private ProgressMetric _metric = ProgressMetric.Sales;

    public ProgressViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
    {
        _db = db;
        _adjustments = adjustments;
        Points = new ObservableCollection<ProgressPoint>();
        RefreshCommand = new SimpleCommand(Refresh);
        RefreshDepartments();
        Refresh();
    }

    public ObservableCollection<DepartmentDefinition> Departments => _departments;
    public IReadOnlyList<ProgressPeriod> Periods { get; } = new[] { ProgressPeriod.Weekly, ProgressPeriod.Monthly, ProgressPeriod.Yearly };
    public IReadOnlyList<ProgressMetric> Metrics { get; } = new[] { ProgressMetric.Sales, ProgressMetric.GrossProfits, ProgressMetric.NetProfits };

    public DepartmentDefinition? SelectedDepartment
    {
        get => _selectedDepartment;
        set { _selectedDepartment = value; RaisePropertyChanged(); Refresh(); }
    }

    public ProgressPeriod Period
    {
        get => _period;
        set { _period = value; RaisePropertyChanged(); Refresh(); }
    }

    public ProgressMetric Metric
    {
        get => _metric;
        set { _metric = value; RaisePropertyChanged(); Refresh(); }
    }

    public ObservableCollection<ProgressPoint> Points { get; }
    public SimpleCommand RefreshCommand { get; }

    public IReadOnlyList<string> Labels => Points.Select(p => p.Label).ToList();
    public IReadOnlyList<decimal> Values => Points.Select(p => p.Value).ToList();

    public void RefreshDepartments()
    {
        _departments.Clear();
        foreach (var d in _db.ListDepartments())
        {
            if (!d.Active) continue;
            _departments.Add(d);
        }

        if (_selectedDepartment is null || !_departments.Any(x => x.Id == _selectedDepartment.Id))
        {
            _selectedDepartment = _departments.FirstOrDefault();
            RaisePropertyChanged(nameof(SelectedDepartment));
        }
    }

    public void Refresh()
    {
        Points.Clear();
        if (SelectedDepartment is null) return;

        static DateOnly EndOfMonth(int year, int month)
        {
            var start = new DateOnly(year, month, 1);
            return start.AddMonths(1).AddDays(-1);
        }

        if (Period == ProgressPeriod.Weekly)
        {
            var end = DateOnly.FromDateTime(DateTime.Today);
            var diff = ((int)end.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            var thisWeekStart = end.AddDays(-diff);

            for (var i = 11; i >= 0; i--)
            {
                var start = thisWeekStart.AddDays(-7 * i);
                var weekEnd = start.AddDays(6);
                var value = ComputeRange(start, weekEnd);
                Points.Add(new ProgressPoint(start.ToString("dd-MMM"), value));
            }
            return;
        }

        if (Period == ProgressPeriod.Monthly)
        {
            var now = DateOnly.FromDateTime(DateTime.Today);
            // Show only completed months unless today is the last day of the month.
            var anchorMonthStart = now == EndOfMonth(now.Year, now.Month)
                ? new DateOnly(now.Year, now.Month, 1)
                : new DateOnly(now.Year, now.Month, 1).AddMonths(-1);

            for (var i = 11; i >= 0; i--)
            {
                var monthStart = anchorMonthStart.AddMonths(-i);
                var value = ComputeMonth(monthStart.Year, monthStart.Month);
                Points.Add(new ProgressPoint(monthStart.ToString("MMM yy"), value));
            }
            return;
        }

        // yearly: last 5 years
        var today = DateOnly.FromDateTime(DateTime.Today);
        // Show only completed years unless today is Dec 31.
        var yNow = (today.Month == 12 && today.Day == 31) ? today.Year : today.Year - 1;
        for (var y = yNow - 4; y <= yNow; y++)
        {
            var value = ComputeYear(y);
            Points.Add(new ProgressPoint(y.ToString(), value));
        }
    }

    private decimal ComputeRange(DateOnly start, DateOnly end)
    {
        return Pick(ComputeWeek(start, end));
    }

    private BakeryWeekReport ComputeWeek(DateOnly start, DateOnly end)
    {
        var unified = _db.ListDepartmentShiftEntries(SelectedDepartment!.Id, start, end);
        var entries = unified.Select(MapToLegacyShiftEntry).ToList();
        var dayAdjustments = BuildLegacyDayAdjustments(unified);
        var daily = BakeryReportCalculator.BuildDailyTotals(start, end, entries, dayAdjustments);
        var (momo, expenses) = _adjustments.GetWeekAdjustments(SelectedDepartment!.Id, start);
        return BakeryReportCalculator.Week(start, end, daily, momo, expenses);
    }

    private decimal ComputeMonth(int year, int month)
    {
        if (SelectedDepartment is null) return 0m;
        return Pick(ComputeMonthReport(year, month));
    }

    private BakeryMonthReport ComputeMonthReport(int year, int month)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var unified = _db.ListDepartmentShiftEntries(SelectedDepartment!.Id, start, end);
        var entries = unified.Select(MapToLegacyShiftEntry).ToList();
        var dayAdjustments = BuildLegacyDayAdjustments(unified);
        var daily = BakeryReportCalculator.BuildDailyTotals(start, end, entries, dayAdjustments);

        var week1 = start;
        var week2 = start.AddDays(7);
        var week3 = start.AddDays(14);
        var week4 = start.AddDays(21);
        var (m1, e1) = _adjustments.GetWeekAdjustments(SelectedDepartment!.Id, week1);
        var (m2, e2) = _adjustments.GetWeekAdjustments(SelectedDepartment!.Id, week2);
        var (m3, e3) = _adjustments.GetWeekAdjustments(SelectedDepartment!.Id, week3);
        var (m4, e4) = _adjustments.GetWeekAdjustments(SelectedDepartment!.Id, week4);

        var weeks = new List<BakeryWeekReport>
        {
            BakeryReportCalculator.Week(week1, Min(end, week1.AddDays(6)), daily, m1, e1),
            BakeryReportCalculator.Week(week2, Min(end, week2.AddDays(6)), daily, m2, e2),
            BakeryReportCalculator.Week(week3, Min(end, week3.AddDays(6)), daily, m3, e3),
            BakeryReportCalculator.Week(week4, end, daily, m4, e4),
        };

        var (rent, payroll) = _adjustments.GetMonthAdjustments(SelectedDepartment!.Id, year, month);
        return BakeryReportCalculator.Month(year, month, weeks, rent, payroll);
    }

    private decimal ComputeYear(int year)
    {
        decimal sum = 0m;
        for (var m = 1; m <= 12; m++)
        {
            sum += ComputeMonth(year, m);
        }
        return sum;
    }

    private decimal Pick(BakeryWeekReport r) => Metric switch
    {
        ProgressMetric.Sales => r.TotalSales,
        ProgressMetric.GrossProfits => r.GrossProfits,
        ProgressMetric.NetProfits => r.NetProfits,
        _ => r.TotalSales,
    };

    private decimal Pick(BakeryMonthReport r) => Metric switch
    {
        ProgressMetric.Sales => r.TotalSales,
        ProgressMetric.GrossProfits => r.GrossProfits,
        ProgressMetric.NetProfits => r.TotalSales - (r.TotalPayouts + r.ExpensesWeekly) - r.Rent - r.Payroll,
        _ => r.TotalSales,
    };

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

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;
}
