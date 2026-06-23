using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class BakeryMonthlyTableViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private long _departmentId;
    private DateTimeOffset _month = DateTimeOffset.Now;

    public BakeryMonthlyTableViewModel(SqliteAppDb db)
    {
        _db = db;
        Rows = new ObservableCollection<BakeryMonthlyRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SetThisMonthCommand = new SimpleCommand(SetThisMonth);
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

    public DateTimeOffset Month
    {
        get => _month;
        set { _month = value; RaisePropertyChanged(); }
    }

    public ObservableCollection<BakeryMonthlyRow> Rows { get; }
    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SetThisMonthCommand { get; }

    private void SetThisMonth()
    {
        Month = DateTimeOffset.Now;
        Refresh();
    }

    public void Refresh()
    {
        if (DepartmentId == 0)
        {
            Rows.Clear();
            return;
        }

        var monthDate = DateOnly.FromDateTime(Month.DateTime);
        var start = new DateOnly(monthDate.Year, monthDate.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        var entries = _db.ListDepartmentShiftEntries(DepartmentId, start, end);

        Rows.Clear();
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            var dayEntries = entries.Where(e => e.Date == d).ToList();
            decimal Sum(Func<DepartmentShiftEntry, decimal> f) => dayEntries.Sum(f);
            decimal SumN(Func<DepartmentShiftEntry, decimal?> f) => dayEntries.Sum(x => f(x) ?? 0m);

            var row = new BakeryMonthlyRow(_db, DepartmentId, d)
            {
                DailySales = Sum(x => x.Sales),
                DailyPayouts = Sum(x => x.Payouts),
                Over = Sum(x => x.Over),
                Short = Sum(x => x.Short),
                PercentagesOut = Sum(x => x.PercentagesOut),
                Deposited = Sum(x => x.Deposits),
                VisaBk = Sum(x => x.Visa),
                VisaEquity = SumN(x => x.VisaEquity),
                VisaBpr = SumN(x => x.VisaBpr),
                Coffee = 0m,
                Delivery = Sum(x => x.Delivery),
                Equity = SumN(x => x.Equity),
                Bpr = SumN(x => x.Bpr),
                AmafiInkoko = SumN(x => x.AmafiInkoko),
                VubaVubaNetReceived = SumN(x => x.VubaVubaNetReceived),
            };
            row.LoadAdjustments();
            Rows.Add(row);
        }
    }
}
