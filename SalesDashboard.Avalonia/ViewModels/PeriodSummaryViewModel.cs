using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class PeriodSummaryViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DateTimeOffset _startDate = DateTimeOffset.Now.Date;
    private DateTimeOffset _endDate = DateTimeOffset.Now.Date;
    private string _summaryText = "";

    public PeriodSummaryViewModel(SqliteAppDb db, Department department)
    {
        _db = db;
        Department = department;
        RefreshCommand = new SimpleCommand(Refresh);
        SetThisMonthCommand = new SimpleCommand(SetThisMonth);
        SetThisWeekCommand = new SimpleCommand(SetThisWeek);
        SetThisYearCommand = new SimpleCommand(SetThisYear);
    }

    public Department Department { get; }

    public DateTimeOffset StartDate
    {
        get => _startDate;
        set { _startDate = value; RaisePropertyChanged(); }
    }

    public DateTimeOffset EndDate
    {
        get => _endDate;
        set { _endDate = value; RaisePropertyChanged(); }
    }

    public string SummaryText
    {
        get => _summaryText;
        private set { _summaryText = value; RaisePropertyChanged(); }
    }

    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SetThisWeekCommand { get; }
    public SimpleCommand SetThisMonthCommand { get; }
    public SimpleCommand SetThisYearCommand { get; }

    private void SetThisWeek()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        // Week starts Monday.
        var delta = ((int)today.DayOfWeek + 6) % 7;
        var start = today.AddDays(-delta);
        var end = start.AddDays(6);
        StartDate = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue));
        EndDate = new DateTimeOffset(end.ToDateTime(TimeOnly.MinValue));
        Refresh();
    }

    private void SetThisMonth()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var start = new DateOnly(today.Year, today.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        StartDate = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue));
        EndDate = new DateTimeOffset(end.ToDateTime(TimeOnly.MinValue));
        Refresh();
    }

    private void SetThisYear()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var start = new DateOnly(today.Year, 1, 1);
        var end = new DateOnly(today.Year, 12, 31);
        StartDate = new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue));
        EndDate = new DateTimeOffset(end.ToDateTime(TimeOnly.MinValue));
        Refresh();
    }

    private void Refresh()
    {
        var start = DateOnly.FromDateTime(StartDate.DateTime);
        var end = DateOnly.FromDateTime(EndDate.DateTime);
        var entries = _db.ListShiftEntries(Department, start, end);
        var summary = ReportSummaryCalculator.Sum(Department, start, end, entries);

        SummaryText =
            $"{Department} {summary.StartDate:yyyy-MM-dd} → {summary.EndDate:yyyy-MM-dd}\n" +
            $"Sales: {summary.Sales:n0} | Payouts: {summary.Payouts:n0} | Over: {summary.Over:n0} | Short: {summary.Short:n0}\n" +
            $"Deposits: {summary.Deposits:n0} | VISA: {summary.Visa:n0} | Coffee: {summary.Coffee:n0} | Delivery: {summary.Delivery:n0}\n" +
            $"Equity: {summary.Equity:n0} | BPR: {summary.Bpr:n0} | IM: {summary.ImBank:n0} | VubaVuba(Net Received): {summary.VubaVubaNetReceived:n0}";
    }
}
