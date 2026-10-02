using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class BakeryYearTableViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private DateTimeOffset _year = DateTimeOffset.Now;

    public BakeryYearTableViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
    {
        _db = db;
        _adjustments = adjustments;
        Rows = new ObservableCollection<BakeryYearTableRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SetThisYearCommand = new SimpleCommand(SetThisYear);
        Refresh();
    }

    public DateTimeOffset Year
    {
        get => _year;
        set { _year = value; RaisePropertyChanged(); }
    }

    public ObservableCollection<BakeryYearTableRow> Rows { get; }
    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SetThisYearCommand { get; }

    private void SetThisYear()
    {
        Year = DateTimeOffset.Now;
        Refresh();
    }

    public void Refresh()
    {
        var year = Year.Year;
        Rows.Clear();

        for (var month = 1; month <= 12; month++)
        {
            var start = new DateOnly(year, month, 1);
            var end = start.AddMonths(1).AddDays(-1);

            var entries = _db.ListShiftEntries(Department.Bakery, start, end);
            var dayAdjustments = _db.ListDayAdjustments(Department.Bakery, start, end);
            var daily = BakeryReportCalculator.BuildDailyTotals(start, end, entries, dayAdjustments);

            var week1Start = start;
            var week2Start = start.AddDays(7);
            var week3Start = start.AddDays(14);
            var week4Start = start.AddDays(21);

            var (m1, e1) = _adjustments.GetWeekAdjustments(week1Start);
            var (m2, e2) = _adjustments.GetWeekAdjustments(week2Start);
            var (m3, e3) = _adjustments.GetWeekAdjustments(week3Start);
            var (m4, e4) = _adjustments.GetWeekAdjustments(week4Start);

            var weeks = new List<BakeryWeekReport>
            {
                BakeryReportCalculator.Week(week1Start, Min(end, week1Start.AddDays(6)), daily, m1, e1),
                BakeryReportCalculator.Week(week2Start, Min(end, week2Start.AddDays(6)), daily, m2, e2),
                BakeryReportCalculator.Week(week3Start, Min(end, week3Start.AddDays(6)), daily, m3, e3),
                BakeryReportCalculator.Week(week4Start, end, daily, m4, e4),
            };

            var (rent, payroll, _, _) = _adjustments.GetMonthAdjustments(year, month);
            var report = BakeryReportCalculator.Month(year, month, weeks, rent, payroll);

            Rows.Add(new BakeryYearTableRow
            {
                Month = start.ToString("MMM"),
                TotalSales = report.TotalSales,
                TotalPayouts = report.TotalPayouts,
                GrossProfits = report.GrossProfits,
                Savings = report.Savings,
                NetProfits = report.NetProfits,
                VisaTotal = report.VisaTotal,
                Missing = report.Missing,
            });
        }
    }

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;
}

