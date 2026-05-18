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
    private string? _meaning;
    private string _expensesText = "0";
    private string _extraIncomeText = "0";
    private string _stuffText = "0";
    private string _inhouseText = "0";
    private bool _isLocked;

    public CafeMonthlyRow(SqliteAppDb db, DateOnly date)
    {
        _db = db;
        Date = date;
        SaveAdjustmentsCommand = new SimpleCommand(SaveAdjustments);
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

    public string? Meaning
    {
        get => _meaning;
        set { _meaning = value; RaisePropertyChanged(); }
    }

    public SimpleCommand SaveAdjustmentsCommand { get; }

    public void LoadAdjustments()
    {
        var a = _db.GetDayAdjustment(Department.Cafe, Date);
        _expenses = a.Expenses;
        _extraIncome = a.ExtraIncome;
        _stuff = a.Stuff;
        _inhouse = a.Inhouse;
        _meaning = a.Meaning;
        _expensesText = FormatMoney(_expenses);
        _extraIncomeText = FormatMoney(_extraIncome);
        _stuffText = FormatMoney(_stuff);
        _inhouseText = FormatMoney(_inhouse);
        RaisePropertyChanged(nameof(Expenses));
        RaisePropertyChanged(nameof(ExtraIncome));
        RaisePropertyChanged(nameof(Stuff));
        RaisePropertyChanged(nameof(Inhouse));
        RaisePropertyChanged(nameof(Meaning));
        RaisePropertyChanged(nameof(ExpensesText));
        RaisePropertyChanged(nameof(ExtraIncomeText));
        RaisePropertyChanged(nameof(StuffText));
        RaisePropertyChanged(nameof(InhouseText));
    }

    private void SaveAdjustments()
    {
        if (IsLocked) return;
        _expenses = ParseMoneyOrZero(_expensesText);
        _extraIncome = ParseMoneyOrZero(_extraIncomeText);
        _stuff = ParseMoneyOrZero(_stuffText);
        _inhouse = ParseMoneyOrZero(_inhouseText);
        RaisePropertyChanged(nameof(Expenses));
        RaisePropertyChanged(nameof(ExtraIncome));
        RaisePropertyChanged(nameof(Stuff));
        RaisePropertyChanged(nameof(Inhouse));

        _db.UpsertDayAdjustment(new DayAdjustment
        {
            Department = Department.Cafe,
            Date = Date,
            Expenses = Expenses,
            ExtraIncome = ExtraIncome,
            Stuff = Stuff,
            Inhouse = Inhouse,
            Meaning = Meaning,
        });

        IsLocked = true;
    }

    private static string FormatMoney(decimal value) => value.ToString("0", CultureInfo.InvariantCulture);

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
