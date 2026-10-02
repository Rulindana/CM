using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;
using System.Globalization;
using System.Linq;
using System.Collections.ObjectModel;

namespace SalesDashboard.Avalonia;

public sealed class BakeryMonthlyRow : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly long _departmentId;

    private decimal _expenses;
    private decimal _extraIncome;
    private decimal _stuff;
    private decimal _inhouse;
    private decimal _advance;
    private decimal _staff;
    private decimal _apartment;
    private decimal _depositsCode;
    private decimal _depositsMomo;
    private string? _meaning;
    private string? _reason;
    private string _expensesText = "0";
    private string _extraIncomeText = "0";
    private string _stuffText = "0";
    private string _inhouseText = "0";
    private string _advanceText = "0";
    private string _staffText = "0";
    private string _apartmentText = "0";
    private string _depositsCodeText = "0";
    private string _depositsMomoText = "0";
    private bool _isLocked;

    public BakeryMonthlyRow(SqliteAppDb db, long departmentId, DateOnly date)
    {
        _db = db;
        _departmentId = departmentId;
        Date = date;
        SaveAdjustmentsCommand = new SimpleCommand(SaveAdjustments);
        BankCells = new ObservableCollection<BankCell>();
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
    public decimal PercentagesOut { get; init; }
    public decimal Deposited { get; init; }
    public decimal VisaBk { get; init; }
    public decimal VisaEquity { get; init; }
    public decimal VisaBpr { get; init; }
    public decimal Coffee { get; init; }
    public decimal Delivery { get; init; }
    public decimal Equity { get; init; }
    public decimal Bpr { get; init; }
    public decimal AmafiInkoko { get; init; }
    public decimal VubaVubaNetReceived { get; init; }

    public ObservableCollection<BankCell> BankCells { get; }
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

    public string? Meaning
    {
        get => _meaning;
        set { _meaning = value; RaisePropertyChanged(); }
    }

    public decimal Advance
    {
        get => _advance;
        set { _advance = value; RaisePropertyChanged(); }
    }

    public string AdvanceText
    {
        get => _advanceText;
        set { _advanceText = value; RaisePropertyChanged(); }
    }

    public decimal Staff
    {
        get => _staff;
        set { _staff = value; RaisePropertyChanged(); }
    }

    public string StaffText
    {
        get => _staffText;
        set { _staffText = value; RaisePropertyChanged(); }
    }

    public decimal Apartment
    {
        get => _apartment;
        set { _apartment = value; RaisePropertyChanged(); }
    }

    public string ApartmentText
    {
        get => _apartmentText;
        set { _apartmentText = value; RaisePropertyChanged(); }
    }

    public decimal DepositsCode
    {
        get => _depositsCode;
        set { _depositsCode = value; RaisePropertyChanged(); }
    }

    public string DepositsCodeText
    {
        get => _depositsCodeText;
        set { _depositsCodeText = value; RaisePropertyChanged(); }
    }

    public decimal DepositsMomo
    {
        get => _depositsMomo;
        set { _depositsMomo = value; RaisePropertyChanged(); }
    }

    public string DepositsMomoText
    {
        get => _depositsMomoText;
        set { _depositsMomoText = value; RaisePropertyChanged(); }
    }

    public string? Reason
    {
        get => _reason;
        set { _reason = value; RaisePropertyChanged(); }
    }

    public SimpleCommand SaveAdjustmentsCommand { get; }

    public void SetBankCells(IEnumerable<BankCell> cells)
    {
        BankCells.Clear();
        foreach (var c in cells)
        {
            BankCells.Add(c);
        }
        RaisePropertyChanged(nameof(BankCells));
    }

    public void SetExtraIncomeCells(IEnumerable<ExtraIncomeCell> cells)
    {
        ExtraIncomeCells.Clear();
        foreach (var c in cells)
        {
            ExtraIncomeCells.Add(c);
        }
        RaisePropertyChanged(nameof(ExtraIncomeCells));
    }

    public sealed class BankCell : NotifyBase
    {
        public long BankId { get; init; }
        public string BankName { get; init; } = "";
        public decimal Amount { get; init; }
        public string AmountLabel => Amount == 0m ? "" : Amount.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public sealed class ExtraIncomeCell : NotifyBase
    {
        public long SourceId { get; init; }
        public string SourceName { get; init; } = "";
        public decimal Amount { get; init; }
        public string AmountLabel => Amount == 0m ? "" : Amount.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public void LoadAdjustments()
    {
        var entries = _db.ListDepartmentShiftEntries(_departmentId, Date).ToList();
        var first = entries.FirstOrDefault();
        // Expenses/ExtraIncome/Stuff/Inhouse are per-day values stored on every shift row.
        // Use only the first shift to avoid double-counting when two shifts exist.
        _expenses = first?.Expenses ?? 0m;
        _extraIncome = first?.ExtraIncome ?? 0m;
        _stuff = first?.Stuff ?? 0m;
        _inhouse = first?.Inhouse ?? 0m;
        _meaning = first?.Meaning;
        _advance = first?.Advance ?? 0m;
        _staff = first?.Staff ?? 0m;
        _apartment = first?.Apartment ?? 0m;
        _depositsCode = first?.DepositsCode ?? 0m;
        _depositsMomo = first?.DepositsMomo ?? 0m;
        _reason = first?.Reason;
        _expensesText = FormatMoney(_expenses);
        _extraIncomeText = FormatMoney(_extraIncome);
        _stuffText = FormatMoney(_stuff);
        _inhouseText = FormatMoney(_inhouse);
        _advanceText = FormatMoney(_advance);
        _staffText = FormatMoney(_staff);
        _apartmentText = FormatMoney(_apartment);
        _depositsCodeText = FormatMoney(_depositsCode);
        _depositsMomoText = FormatMoney(_depositsMomo);
        RaisePropertyChanged(nameof(Expenses));
        RaisePropertyChanged(nameof(ExtraIncome));
        RaisePropertyChanged(nameof(Stuff));
        RaisePropertyChanged(nameof(Inhouse));
        RaisePropertyChanged(nameof(Meaning));
        RaisePropertyChanged(nameof(ExpensesText));
        RaisePropertyChanged(nameof(ExtraIncomeText));
        RaisePropertyChanged(nameof(StuffText));
        RaisePropertyChanged(nameof(InhouseText));
        RaisePropertyChanged(nameof(Advance));
        RaisePropertyChanged(nameof(Staff));
        RaisePropertyChanged(nameof(Apartment));
        RaisePropertyChanged(nameof(DepositsCode));
        RaisePropertyChanged(nameof(DepositsMomo));
        RaisePropertyChanged(nameof(Reason));
        RaisePropertyChanged(nameof(AdvanceText));
        RaisePropertyChanged(nameof(StaffText));
        RaisePropertyChanged(nameof(ApartmentText));
        RaisePropertyChanged(nameof(DepositsCodeText));
        RaisePropertyChanged(nameof(DepositsMomoText));
    }

    private void SaveAdjustments()
    {
        if (IsLocked) return;
        _expenses = ParseMoneyOrZero(_expensesText);
        _extraIncome = ParseMoneyOrZero(_extraIncomeText);
        _stuff = ParseMoneyOrZero(_stuffText);
        _inhouse = ParseMoneyOrZero(_inhouseText);
        _advance = ParseMoneyOrZero(_advanceText);
        _staff = ParseMoneyOrZero(_staffText);
        _apartment = ParseMoneyOrZero(_apartmentText);
        _depositsCode = ParseMoneyOrZero(_depositsCodeText);
        _depositsMomo = ParseMoneyOrZero(_depositsMomoText);
        RaisePropertyChanged(nameof(Expenses));
        RaisePropertyChanged(nameof(ExtraIncome));
        RaisePropertyChanged(nameof(Stuff));
        RaisePropertyChanged(nameof(Inhouse));
        RaisePropertyChanged(nameof(Advance));
        RaisePropertyChanged(nameof(Staff));
        RaisePropertyChanged(nameof(Apartment));
        RaisePropertyChanged(nameof(DepositsCode));
        RaisePropertyChanged(nameof(DepositsMomo));

        _db.UpsertDepartmentDayAdjustments(
            _departmentId,
            Date,
            Expenses,
            ExtraIncome,
            Stuff,
            Inhouse,
            Meaning,
            Advance,
            Staff,
            Apartment,
            Reason,
            DepositsCode,
            DepositsMomo);

        IsLocked = true;
    }

    private static string FormatMoney(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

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
