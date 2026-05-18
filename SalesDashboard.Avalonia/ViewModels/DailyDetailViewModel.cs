using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class DailyDetailViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DateTimeOffset _date = DateTimeOffset.Now.Date;
    private string _totalsText = "";
    private string _totalsLeftText = "";
    private string _totalsMiddleText = "";
    private string _totalsRightText = "";

    public DailyDetailViewModel(SqliteAppDb db, Department department)
    {
        _db = db;
        Department = department;
        Entries = new ObservableCollection<ShiftEntry>();
        MatrixRows = new ObservableCollection<DailyMatrixRow>();
        RefreshCommand = new SimpleCommand(Refresh);
    }

    public Department Department { get; }

    public DateTimeOffset Date
    {
        get => _date;
        set
        {
            _date = value;
            RaisePropertyChanged();
            Refresh();
        }
    }

    public ObservableCollection<ShiftEntry> Entries { get; }
    public ObservableCollection<DailyMatrixRow> MatrixRows { get; }

    public string TotalsText
    {
        get => _totalsText;
        private set { _totalsText = value; RaisePropertyChanged(); }
    }

    public string TotalsLeftText
    {
        get => _totalsLeftText;
        private set { _totalsLeftText = value; RaisePropertyChanged(); }
    }

    public string TotalsRightText
    {
        get => _totalsRightText;
        private set { _totalsRightText = value; RaisePropertyChanged(); }
    }

    public string TotalsMiddleText
    {
        get => _totalsMiddleText;
        private set { _totalsMiddleText = value; RaisePropertyChanged(); }
    }

    public SimpleCommand RefreshCommand { get; }

    public void Refresh()
    {
        var date = DateOnly.FromDateTime(Date.DateTime);
        var shifts = _db.ListShiftEntries(Department, date);
        var adjustment = _db.GetDayAdjustment(Department, date);

        Entries.Clear();
        foreach (var s in shifts) Entries.Add(s);

        var totals = DailyTotalsCalculator.Sum(Department, date, shifts);
        // Keep exactly 5 lines per column (matches the desired UI layout).
        TotalsLeftText =
            $"Sales: {totals.Sales:n0}\n" +
            $"Payout: {totals.Payouts:n0}\n" +
            $"Short: {totals.Short:n0}\n" +
            $"Over: {totals.Over:n0}\n" +
            $"VISA: {totals.Visa:n0}";

        TotalsMiddleText =
            $"Coffee: {totals.Coffee:n0}\n" +
            $"Deposits: {totals.Deposits:n0}\n" +
            $"VubaVuba(Net): {totals.VubaVubaNetReceived:n0}\n" +
            $"Equity: {totals.Equity:n0}\n" +
            $"BPR: {totals.Bpr:n0}";

        TotalsRightText =
            $"Expenses: {adjustment.Expenses:n0}\n" +
            $"Extra Income: {adjustment.ExtraIncome:n0}\n" +
            $"Stuff: {adjustment.Stuff:n0}\n" +
            $"Inhouse: {adjustment.Inhouse:n0}\n" +
            $"Meaning: {adjustment.Meaning}";

        TotalsText = TotalsLeftText + "\n" + TotalsMiddleText + "\n" + TotalsRightText;

        var am = shifts.FirstOrDefault(x => x.Shift == ShiftType.AM);
        var pm = shifts.FirstOrDefault(x => x.Shift == ShiftType.PM);

        MatrixRows.Clear();
        if (Department == Department.Bakery)
        {
            Add("Sales", am?.Sales, pm?.Sales);
            Add("Payouts", am?.Payouts, pm?.Payouts);
            Add("Over", am?.Over, pm?.Over);
            Add("Short", am?.Short, pm?.Short);
            Add("Coffee", am?.Coffee, pm?.Coffee);
            Add("VISA", am?.Visa, pm?.Visa);
            Add("Deposits", am?.Deposits, pm?.Deposits);
        }
        else
        {
            Add("Sales", am?.Sales, pm?.Sales);
            Add("Payouts", am?.Payouts, pm?.Payouts);
            Add("Over", am?.Over, pm?.Over);
            Add("Short", am?.Short, pm?.Short);
            Add("AMAFI / INKOKO", am?.AmafiInkoko, pm?.AmafiInkoko);
            Add("VubaVuba (Net)", am?.VubaVubaNetReceived, pm?.VubaVubaNetReceived);
            Add("VISA BK", am?.Visa, pm?.Visa);
            Add("Equity", am?.Equity, pm?.Equity);
            Add("BPR", am?.Bpr, pm?.Bpr);
            Add("Deposits", am?.Deposits, pm?.Deposits);
        }

        void Add(string item, decimal? amVal, decimal? pmVal)
        {
            MatrixRows.Add(new DailyMatrixRow
            {
                Item = item,
                AM = amVal ?? 0m,
                PM = pmVal ?? 0m,
            });
        }
    }
}
