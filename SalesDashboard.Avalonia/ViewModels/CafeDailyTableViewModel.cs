using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class CafeDailyTableViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DateTimeOffset _date = DateTimeOffset.Now.Date;
    private string _expenses = "";
    private string _extraIncome = "";
    private string _stuff = "";
    private string _inhouse = "";
    private string? _meaning;
    private string _message = "";

    public CafeDailyTableViewModel(SqliteAppDb db)
    {
        _db = db;
        Rows = new ObservableCollection<CafeMonthlyRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SaveAdjustmentsCommand = new SimpleCommand(SaveAdjustments);
        SaveRowAdjustmentsCommand = new SimpleCommand(SaveRowAdjustments, () => Rows.Count > 0);
        Refresh();
    }

    public DateTimeOffset Date
    {
        get => _date;
        set
        {
            _date = value;
            RaisePropertyChanged();
        }
    }

    public ObservableCollection<CafeMonthlyRow> Rows { get; }
    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SaveAdjustmentsCommand { get; }
    public SimpleCommand SaveRowAdjustmentsCommand { get; }

    public string Expenses
    {
        get => _expenses;
        set { _expenses = value; RaisePropertyChanged(); }
    }

    public string ExtraIncome
    {
        get => _extraIncome;
        set { _extraIncome = value; RaisePropertyChanged(); }
    }

    public string Stuff
    {
        get => _stuff;
        set { _stuff = value; RaisePropertyChanged(); }
    }

    public string Inhouse
    {
        get => _inhouse;
        set { _inhouse = value; RaisePropertyChanged(); }
    }

    public string? Meaning
    {
        get => _meaning;
        set { _meaning = value; RaisePropertyChanged(); }
    }

    public string Message
    {
        get => _message;
        private set { _message = value; RaisePropertyChanged(); }
    }

    public void Refresh()
    {
        Refresh(loadInputsFromRow: true);
    }

    public void RefreshTableOnly()
    {
        Refresh(loadInputsFromRow: false);
    }

    private void Refresh(bool loadInputsFromRow)
    {
        var d = DateOnly.FromDateTime(Date.DateTime);
        var dayEntries = _db.ListShiftEntries(Department.Cafe, d).ToList();
        decimal Sum(Func<ShiftEntry, decimal> f) => dayEntries.Sum(f);

        Rows.Clear();
        var row = new CafeMonthlyRow(_db, d)
        {
            DailySales = Sum(x => x.Sales),
            DailyPayouts = Sum(x => x.Payouts),
            Over = Sum(x => x.Over),
            Short = Sum(x => x.Short),
            Deposited = Sum(x => x.Deposits),
            VisaBk = Sum(x => x.Visa),
            Equity = Sum(x => x.Equity ?? 0m),
            Bpr = Sum(x => x.Bpr ?? 0m),
            AmafiInkoko = Sum(x => x.AmafiInkoko ?? 0m),
            VubaVubaNet = Sum(x => x.VubaVubaNetReceived ?? 0m),
            Delivery = Sum(x => x.Delivery),
        };
        row.LoadAdjustments();
        Rows.Add(row);
        SaveRowAdjustmentsCommand.RaiseCanExecuteChanged();

        if (loadInputsFromRow)
        {
            _expenses = row.Expenses == 0m ? "" : row.Expenses.ToString("0.##");
            _extraIncome = row.ExtraIncome == 0m ? "" : row.ExtraIncome.ToString("0.##");
            _stuff = row.Stuff == 0m ? "" : row.Stuff.ToString("0.##");
            _inhouse = row.Inhouse == 0m ? "" : row.Inhouse.ToString("0.##");
            _meaning = row.Meaning;
            RaisePropertyChanged(nameof(Expenses));
            RaisePropertyChanged(nameof(ExtraIncome));
            RaisePropertyChanged(nameof(Stuff));
            RaisePropertyChanged(nameof(Inhouse));
            RaisePropertyChanged(nameof(Meaning));
        }
        Message = "";
    }

    private void SaveRowAdjustments()
    {
        if (Rows.Count == 0) return;
        Rows[0].SaveAdjustmentsCommand.Execute(null);
        Refresh();
    }

    private void SaveAdjustments()
    {
        var d = DateOnly.FromDateTime(Date.DateTime);
        if (!TryParseMoney(Expenses, out var expenses) ||
            !TryParseMoney(ExtraIncome, out var extraIncome) ||
            !TryParseMoney(Stuff, out var stuff) ||
            !TryParseMoney(Inhouse, out var inhouse))
        {
            Message = "Please enter valid numbers (or leave blank).";
            return;
        }

        _db.UpsertDayAdjustment(new DayAdjustment
        {
            Department = Department.Cafe,
            Date = d,
            Expenses = expenses,
            ExtraIncome = extraIncome,
            Stuff = stuff,
            Inhouse = inhouse,
            Meaning = Meaning,
        });

        if (Rows.Count > 0)
        {
            Rows[0].LoadAdjustments();
        }

        // Clear input boxes so the user can type the next values.
        _expenses = "";
        _extraIncome = "";
        _stuff = "";
        _inhouse = "";
        _meaning = null;
        RaisePropertyChanged(nameof(Expenses));
        RaisePropertyChanged(nameof(ExtraIncome));
        RaisePropertyChanged(nameof(Stuff));
        RaisePropertyChanged(nameof(Inhouse));
        RaisePropertyChanged(nameof(Meaning));
        Refresh(loadInputsFromRow: false);
        Message = "Saved.";
    }

    private static bool TryParseMoney(string? text, out decimal value)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            value = 0m;
            return true;
        }

        return decimal.TryParse(text.Trim(), out value);
    }
}
