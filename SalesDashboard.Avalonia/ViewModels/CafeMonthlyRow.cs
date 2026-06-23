using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;
using System.Globalization;

namespace SalesDashboard.Avalonia;

public sealed class CafeMonthlyRow : NotifyBase
{
    private readonly SqliteAppDb _db;

    private decimal _expenses;
    private decimal _extraIncome;
    private decimal _stuff;
    private decimal _inhouse;
    private decimal _depositsMomo;
    private decimal _advance;
    private string? _meaning;
    private string _expensesText = "0";
    private string _extraIncomeText = "0";
    private string _stuffText = "0";
    private string _inhouseText = "0";
    private string _depositsMomoText = "0";
    private string _advanceText = "0";
    private bool _isLocked;

    public CafeMonthlyRow(SqliteAppDb db, DateOnly date)
    {
        _db = db;
        Date = date;
        SaveAdjustmentsCommand = new SimpleCommand(SaveAdjustments);
        ExtraIncomeCells = new ObservableCollection<ExtraIncomeCell>();
    }

    public DateOnly Date { get; }
    public bool IsTotalRow { get; init; }
    public string? LabelOverride { get; init; }
    public string DateLabel => LabelOverride ?? Date.ToString("dd-MMM");

    public decimal DailySales { get; init; }
    public decimal DailyPayouts { get; init; }
    public decimal Over { get; init; }
    public decimal Short { get; init; }
    public decimal Deposited { get; init; }

    public decimal VisaBk { get; init; }
    public decimal Equity { get; init; }
    public decimal Bpr { get; init; }

    public decimal AmafiInkoko { get; init; }
    public decimal VubaVubaNet { get; init; }
    public decimal Delivery { get; init; }

    public ObservableCollection<ExtraIncomeCell> ExtraIncomeCells { get; }

    public bool IsLocked
    {
        get => _isLocked;
        set { _isLocked = value; RaisePropertyChanged(); }
    }

    public decimal Expenses
    {
        get => _expenses;
        set { _expenses = value; RaisePropertyChanged(); }
    }

    public string ExpensesText
    {
        get => _expensesText;
        set
        {
            _expensesText = value;
            RaisePropertyChanged();
        }
    }

    public decimal ExtraIncome
    {
        get => _extraIncome;
        set { _extraIncome = value; RaisePropertyChanged(); }
    }

    public string ExtraIncomeText
    {
        get => _extraIncomeText;
        set
        {
            _extraIncomeText = value;
            RaisePropertyChanged();
        }
    }

    public decimal Stuff
    {
        get => _stuff;
        set { _stuff = value; RaisePropertyChanged(); }
    }

    public string StuffText
    {
        get => _stuffText;
        set
        {
            _stuffText = value;
            RaisePropertyChanged();
        }
    }

    public decimal Inhouse
    {
        get => _inhouse;
        set { _inhouse = value; RaisePropertyChanged(); }
    }

    public string InhouseText
    {
        get => _inhouseText;
        set
        {
            _inhouseText = value;
            RaisePropertyChanged();
        }
    }

    public decimal DepositsMomo
    {
        get => _depositsMomo;
        set { _depositsMomo = value; RaisePropertyChanged(); }
    }

    public string DepositsMomoText
    {
        get => _depositsMomoText;
        set
        {
            _depositsMomoText = value;
            RaisePropertyChanged();
        }
    }

    public decimal Advance
    {
        get => _advance;
        set { _advance = value; RaisePropertyChanged(); }
    }

    public string AdvanceText
    {
        get => _advanceText;
        set
        {
            _advanceText = value;
            RaisePropertyChanged();
        }
    }

    public string? Meaning
    {
        get => _meaning;
        set { _meaning = value; RaisePropertyChanged(); }
    }

    public SimpleCommand SaveAdjustmentsCommand { get; }

    public void SetExtraIncomeCells(IEnumerable<ExtraIncomeCell> cells)
    {
        ExtraIncomeCells.Clear();
        foreach (var c in cells)
        {
            ExtraIncomeCells.Add(c);
        }
        RaisePropertyChanged(nameof(ExtraIncomeCells));
    }

    public void LoadAdjustments()
    {
        var a = _db.GetDayAdjustment(Department.Cafe, Date);
        _expenses = a.Expenses;
        _extraIncome = a.ExtraIncome;
        _stuff = a.Stuff;
        _inhouse = a.Inhouse;
        _depositsMomo = a.DepositsMomo;
        _advance = a.Advance;
        _meaning = a.Meaning;
        _expensesText = FormatMoney(_expenses);
        _extraIncomeText = FormatMoney(_extraIncome);
        _stuffText = FormatMoney(_stuff);
        _inhouseText = FormatMoney(_inhouse);
        _depositsMomoText = FormatMoney(_depositsMomo);
        _advanceText = FormatMoney(_advance);
        RaisePropertyChanged(nameof(Expenses));
        RaisePropertyChanged(nameof(ExtraIncome));
        RaisePropertyChanged(nameof(Stuff));
        RaisePropertyChanged(nameof(Inhouse));
        RaisePropertyChanged(nameof(DepositsMomo));
        RaisePropertyChanged(nameof(Advance));
        RaisePropertyChanged(nameof(Meaning));
        RaisePropertyChanged(nameof(ExpensesText));
        RaisePropertyChanged(nameof(ExtraIncomeText));
        RaisePropertyChanged(nameof(StuffText));
        RaisePropertyChanged(nameof(InhouseText));
        RaisePropertyChanged(nameof(DepositsMomoText));
        RaisePropertyChanged(nameof(AdvanceText));
    }

    private void SaveAdjustments()
    {
        if (IsLocked) return;
        _expenses = ParseMoneyOrZero(_expensesText);
        _extraIncome = ParseMoneyOrZero(_extraIncomeText);
        _stuff = ParseMoneyOrZero(_stuffText);
        _inhouse = ParseMoneyOrZero(_inhouseText);
        _depositsMomo = ParseMoneyOrZero(_depositsMomoText);
        _advance = ParseMoneyOrZero(_advanceText);
        RaisePropertyChanged(nameof(Expenses));
        RaisePropertyChanged(nameof(ExtraIncome));
        RaisePropertyChanged(nameof(Stuff));
        RaisePropertyChanged(nameof(Inhouse));
        RaisePropertyChanged(nameof(DepositsMomo));
        RaisePropertyChanged(nameof(Advance));

        _db.UpsertDayAdjustment(new DayAdjustment
        {
            Department = Department.Cafe,
            Date = Date,
            Expenses = Expenses,
            ExtraIncome = ExtraIncome,
            Stuff = Stuff,
            Inhouse = Inhouse,
            Meaning = Meaning,
            DepositsMomo = DepositsMomo,
            Advance = Advance,
        });

        IsLocked = true;
    }

    private static string FormatMoney(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    public sealed class ExtraIncomeCell : NotifyBase
    {
        public long SourceId { get; init; }
        public string SourceName { get; init; } = "";
        public decimal Amount { get; init; }
        public string AmountLabel => Amount == 0m ? "" : Amount.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static decimal ParseMoneyOrZero(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0m;

        var trimmed = text.Trim();
        var styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint;

        if (decimal.TryParse(trimmed, styles, CultureInfo.CurrentCulture, out var current))
            return current;
        if (decimal.TryParse(trimmed, styles, CultureInfo.InvariantCulture, out var invariant))
            return invariant;

        return 0m;
    }
}
