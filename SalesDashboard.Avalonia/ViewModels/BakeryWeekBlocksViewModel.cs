using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed record BakeryWeekBlockRow
{
    public string Label { get; init; } = "";
    public decimal Value { get; init; }
    public decimal? Average { get; init; }
    public string? Background { get; init; }
    public string? Foreground { get; init; }
}

public sealed class BakeryWeekBlockViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private decimal _momoCharges;
    private decimal _expensesWeekly;

    public BakeryWeekBlockViewModel(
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
    public string Title => $"WEEK {WeekIndex}";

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
        var entries = _db.ListShiftEntries(Department.Bakery, monthStart, monthEnd);
        var dayAdjustments = _db.ListDayAdjustments(Department.Bakery, monthStart, monthEnd);
        var daily = BakeryReportCalculator.BuildDailyTotals(monthStart, monthEnd, entries, dayAdjustments);
        var (momo, expenses) = _adjustments.GetWeekAdjustments(Start);
        MomoCharges = momo;
        ExpensesWeekly = expenses;

        var report = BakeryReportCalculator.Week(Start, End, daily, MomoCharges, ExpensesWeekly);

        Rows.Clear();

        var days = (End.DayNumber - Start.DayNumber) + 1;
        var avgDivisor = days <= 0 ? 1 : days;

        Rows.Add(new BakeryWeekBlockRow { Label = "TOTAL SALES", Value = report.TotalSales, Average = report.TotalSales / avgDivisor, Background = "#2E6B3E" });
        Rows.Add(new BakeryWeekBlockRow { Label = "TOTAL PAYOUTS/DAILY", Value = report.TotalPayouts, Average = report.TotalPayouts / avgDivisor, Background = "#C49A2F" });
        Rows.Add(new BakeryWeekBlockRow { Label = "GROSS PROFITS", Value = report.GrossProfits, Average = report.GrossProfits / avgDivisor, Background = "#1D4B8F" });

        Rows.Add(new BakeryWeekBlockRow { Label = "SHORT", Value = report.Shorts, Background = "#8B1C2A" });
        Rows.Add(new BakeryWeekBlockRow { Label = "ADVANCE", Value = report.MomoCharges, Background = "#8B1C2A" });
        Rows.Add(new BakeryWeekBlockRow { Label = "TOTAL", Value = report.ShortsAndMomo, Background = "#8B1C2A" });

        Rows.Add(new BakeryWeekBlockRow { Label = "MONEY RECEIVED TO CODE", Value = report.MoneyDepositedPhone, Background = "#2E6B3E" });
        Rows.Add(new BakeryWeekBlockRow { Label = "EXPENSES/WEEKLY", Value = report.ExpensesWeekly, Background = "#8B1C2A" });
        Rows.Add(new BakeryWeekBlockRow { Label = "SAVINGS", Value = report.Savings, Background = "#E0B84E" });
        Rows.Add(new BakeryWeekBlockRow { Label = "NET PROFITS", Value = report.NetProfits, Background = "#1D4B8F" });
        Rows.Add(new BakeryWeekBlockRow { Label = "MISSING", Value = report.Missing, Background = "#E0B84E" });
    }

    private void SaveAdjustments()
    {
        _adjustments.UpsertWeekAdjustments(Start, MomoCharges, ExpensesWeekly);
        Refresh();
    }
}

public sealed class BakeryWeekBlocksViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;

    public BakeryWeekBlocksViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
    {
        _db = db;
        _adjustments = adjustments;
        Refresh();
    }

    public BakeryWeekBlockViewModel Week1 { get; private set; } = null!;
    public BakeryWeekBlockViewModel Week2 { get; private set; } = null!;
    public BakeryWeekBlockViewModel Week3 { get; private set; } = null!;
    public BakeryWeekBlockViewModel Week4 { get; private set; } = null!;

    public void Refresh()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        Week1 = new BakeryWeekBlockViewModel(_db, _adjustments, monthStart, monthStart.AddDays(6));
        Week2 = new BakeryWeekBlockViewModel(_db, _adjustments, monthStart.AddDays(7), monthStart.AddDays(13));
        Week3 = new BakeryWeekBlockViewModel(_db, _adjustments, monthStart.AddDays(14), monthStart.AddDays(20));
        Week4 = new BakeryWeekBlockViewModel(_db, _adjustments, monthStart.AddDays(21), monthEnd);
        RaisePropertyChanged(nameof(Week1));
        RaisePropertyChanged(nameof(Week2));
        RaisePropertyChanged(nameof(Week3));
        RaisePropertyChanged(nameof(Week4));
    }
}
