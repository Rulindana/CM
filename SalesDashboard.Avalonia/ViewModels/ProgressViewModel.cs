using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;
using System;

namespace SalesDashboard.Avalonia;

public enum ProgressPeriod
{
    Daily = 0,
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
        Points.CollectionChanged += (_, _) =>
        {
            RaisePropertyChanged(nameof(Labels));
            RaisePropertyChanged(nameof(Values));
        };
        RefreshCommand = new SimpleCommand(Refresh);
        RefreshDepartments();
        Refresh();
    }

    public ObservableCollection<DepartmentDefinition> Departments => _departments;
    public IReadOnlyList<ProgressPeriod> Periods { get; } = new[] { ProgressPeriod.Daily, ProgressPeriod.Weekly, ProgressPeriod.Monthly, ProgressPeriod.Yearly };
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
            => new DateOnly(year, month, 1).AddMonths(1).AddDays(-1);

        static DateOnly StartOfWeek(DateOnly d)
        {
            var diff = ((int)d.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            return d.AddDays(-diff);
        }

        var today = DateOnly.FromDateTime(DateTime.Today);

        if (Period == ProgressPeriod.Daily)
        {
            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var monthEnd = EndOfMonth(today.Year, today.Month);
            var unified = _db.ListDepartmentShiftEntries(SelectedDepartment.Id, monthStart, monthEnd);
            var entries = unified.Select(MapToLegacyShiftEntry).ToList();
            var dayAdjustments = BuildLegacyDayAdjustments(unified);
            var daily = BakeryReportCalculator.BuildDailyTotals(monthStart, monthEnd, entries, dayAdjustments);

            for (var d = monthStart; d <= monthEnd; d = d.AddDays(1))
            {
                var report = BakeryReportCalculator.Week(d, d, daily, momoCharges: 0m, expensesWeekly: 0m);
                Points.Add(new ProgressPoint(d.Day.ToString(), Pick(report)));
            }
            return;
        }

        if (Period == ProgressPeriod.Weekly)
        {
            var start = StartOfWeek(today);
            var end = start.AddDays(6);
            var unified = _db.ListDepartmentShiftEntries(SelectedDepartment.Id, start, end);
            var entries = unified.Select(MapToLegacyShiftEntry).ToList();
            var dayAdjustments = BuildLegacyDayAdjustments(unified);
            var daily = BakeryReportCalculator.BuildDailyTotals(start, end, entries, dayAdjustments);

            for (var i = 0; i < 7; i++)
            {
                var d = start.AddDays(i);
                var report = BakeryReportCalculator.Week(d, d, daily, momoCharges: 0m, expensesWeekly: 0m);
                Points.Add(new ProgressPoint(d.ToString("ddd"), Pick(report)));
            }
            return;
        }

        if (Period == ProgressPeriod.Monthly)
        {
            var monthStart = new DateOnly(today.Year, today.Month, 1);
            var monthEnd = EndOfMonth(today.Year, today.Month);
            var weekStarts = new[]
            {
                monthStart,
                monthStart.AddDays(7),
                monthStart.AddDays(14),
                monthStart.AddDays(21),
                monthStart.AddDays(28),
            };

            for (var i = 0; i < weekStarts.Length; i++)
            {
                var start = weekStarts[i];
                if (start > monthEnd) break;
                var end = Min(monthEnd, start.AddDays(6));
                var value = ComputeRange(start, end);
                Points.Add(new ProgressPoint($"W{i + 1}", value));
            }
            return;
        }

        // yearly: Jan..Dec
        for (var m = 1; m <= 12; m++)
        {
            var value = ComputeMonth(today.Year, m);
            Points.Add(new ProgressPoint(new DateOnly(today.Year, m, 1).ToString("MMM"), value));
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

        var (rent, payroll, _, _) = _adjustments.GetMonthAdjustments(SelectedDepartment!.Id, year, month);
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
