using System.Collections.ObjectModel;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public enum CustomProgressPeriod
{
    Weekly = 1,
    Monthly = 2,
    Yearly = 3,
}

public enum CustomProgressMetric
{
    Sales = 1,
    Gross = 2,
    Deposits = 3,
}

public sealed record CustomProgressPoint(string Label, decimal Value);

public sealed class CustomProgressViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DepartmentConfigRow? _department;
    private CustomProgressPeriod _period = CustomProgressPeriod.Weekly;
    private CustomProgressMetric _metric = CustomProgressMetric.Sales;

    public CustomProgressViewModel(SqliteAppDb db)
    {
        _db = db;
        Points = new ObservableCollection<CustomProgressPoint>();
        Points.CollectionChanged += (_, _) =>
        {
            RaisePropertyChanged(nameof(Labels));
            RaisePropertyChanged(nameof(Values));
        };
        RefreshCommand = new SimpleCommand(Refresh);
    }

    public DepartmentConfigRow? Department
    {
        get => _department;
        set { _department = value; RaisePropertyChanged(); Refresh(); }
    }

    public CustomProgressPeriod Period
    {
        get => _period;
        set { _period = value; RaisePropertyChanged(); Refresh(); }
    }

    public CustomProgressMetric Metric
    {
        get => _metric;
        set { _metric = value; RaisePropertyChanged(); Refresh(); }
    }

    public ObservableCollection<CustomProgressPoint> Points { get; }
    public SimpleCommand RefreshCommand { get; }

    public IReadOnlyList<string> Labels => Points.Select(p => p.Label).ToList();
    public IReadOnlyList<decimal> Values => Points.Select(p => p.Value).ToList();

    public IReadOnlyList<CustomProgressPeriod> Periods { get; } = new[] { CustomProgressPeriod.Weekly, CustomProgressPeriod.Monthly, CustomProgressPeriod.Yearly };
    public IReadOnlyList<CustomProgressMetric> Metrics { get; } = new[] { CustomProgressMetric.Sales, CustomProgressMetric.Gross, CustomProgressMetric.Deposits };

    public void Refresh()
    {
        Points.Clear();
        if (Department is null) return;

        if (Period == CustomProgressPeriod.Weekly)
        {
            var end = DateOnly.FromDateTime(DateTime.Today);
            var diff = ((int)end.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            var thisWeekStart = end.AddDays(-diff);
            for (var i = 11; i >= 0; i--)
            {
                var start = thisWeekStart.AddDays(-7 * i);
                var weekEnd = start.AddDays(6);
                Points.Add(new CustomProgressPoint(start.ToString("dd-MMM"), ComputeRange(start, weekEnd)));
            }
            return;
        }

        if (Period == CustomProgressPeriod.Monthly)
        {
            var now = DateOnly.FromDateTime(DateTime.Today);
            var monthStart = new DateOnly(now.Year, now.Month, 1);
            for (var i = 11; i >= 0; i--)
            {
                var m = monthStart.AddMonths(-i);
                var start = new DateOnly(m.Year, m.Month, 1);
                var end = start.AddMonths(1).AddDays(-1);
                Points.Add(new CustomProgressPoint(start.ToString("MMM yy"), ComputeRange(start, end)));
            }
            return;
        }

        var yNow = DateOnly.FromDateTime(DateTime.Today).Year;
        for (var y = yNow - 4; y <= yNow; y++)
        {
            var start = new DateOnly(y, 1, 1);
            var end = new DateOnly(y, 12, 31);
            Points.Add(new CustomProgressPoint(y.ToString(), ComputeRange(start, end)));
        }
    }

    private decimal ComputeRange(DateOnly start, DateOnly end)
    {
        var entries = _db.ListDepartmentShiftEntries(Department!.Id, start, end);
        return Metric switch
        {
            CustomProgressMetric.Sales => entries.Sum(x => x.Sales),
            CustomProgressMetric.Gross => entries.Sum(x => x.Sales) - entries.Sum(x => x.Payouts),
            CustomProgressMetric.Deposits => entries.Sum(x => x.Deposits),
            _ => entries.Sum(x => x.Sales),
        };
    }
}
