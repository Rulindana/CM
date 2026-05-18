using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class CafeMonthlyTableViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DateTimeOffset _month = DateTimeOffset.Now;

    public CafeMonthlyTableViewModel(SqliteAppDb db)
    {
        _db = db;
        Rows = new ObservableCollection<CafeMonthlyRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SetThisMonthCommand = new SimpleCommand(SetThisMonth);
        Refresh();
    }

    public DateTimeOffset Month
    {
        get => _month;
        set { _month = value; RaisePropertyChanged(); }
    }

    public ObservableCollection<CafeMonthlyRow> Rows { get; }
    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SetThisMonthCommand { get; }

    private void SetThisMonth()
    {
        Month = DateTimeOffset.Now;
        Refresh();
    }

    public void Refresh()
    {
        var monthDate = DateOnly.FromDateTime(Month.DateTime);
        var start = new DateOnly(monthDate.Year, monthDate.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        var entries = _db.ListShiftEntries(Department.Cafe, start, end);

        Rows.Clear();
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            var dayEntries = entries.Where(e => e.Date == d).ToList();
            decimal Sum(Func<ShiftEntry, decimal> f) => dayEntries.Sum(f);
            decimal SumN(Func<ShiftEntry, decimal?> f) => dayEntries.Sum(x => f(x) ?? 0m);

            var row = new CafeMonthlyRow(_db, d)
            {
                DailySales = Sum(x => x.Sales),
                DailyPayouts = Sum(x => x.Payouts),
                Over = Sum(x => x.Over),
                Short = Sum(x => x.Short),
                Deposited = Sum(x => x.Deposits),
                VisaBk = Sum(x => x.Visa),
                Equity = SumN(x => x.Equity),
                Bpr = SumN(x => x.Bpr),
                AmafiInkoko = SumN(x => x.AmafiInkoko),
                VubaVubaNet = SumN(x => x.VubaVubaNetReceived),
                Delivery = Sum(x => x.Delivery),
            };
            row.LoadAdjustments();
            Rows.Add(row);
        }
    }
}

