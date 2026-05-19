using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;
using System.Linq;

namespace SalesDashboard.Avalonia;

public sealed class BakeryDailyTableViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private long _departmentId;
    private DateTimeOffset _date = DateTimeOffset.Now.Date;
    private string _expenses = "";
    private string _extraIncome = "";
    private string _stuff = "";
    private string _inhouse = "";
    private string _advance = "";
    private string _apartment = "";
    private string _depositsCode = "";
    private string _depositsMomo = "";
    private string? _meaning;
    private string? _reason;
    private string _message = "";
    private bool _isLocked;

    public BakeryDailyTableViewModel(SqliteAppDb db)
    {
        _db = db;
        Rows = new ObservableCollection<BakeryMonthlyRow>();
        BankColumns = new ObservableCollection<BankColumn>();
        RefreshCommand = new SimpleCommand(Refresh);
        SaveAdjustmentsCommand = new SimpleCommand(SaveAdjustments);
        SaveRowAdjustmentsCommand = new SimpleCommand(SaveRowAdjustments, () => Rows.Count > 0);
        UnlockCommand = new SimpleCommand(Unlock, () => _isLocked);
        RefreshTableOnly();
    }

    public long DepartmentId
    {
        get => _departmentId;
        set
        {
            if (_departmentId == value) return;
            _departmentId = value;
            RaisePropertyChanged();
            RefreshTableOnly();
        }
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

    public ObservableCollection<BakeryMonthlyRow> Rows { get; }
    public ObservableCollection<BankColumn> BankColumns { get; }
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

    public string Advance
    {
        get => _advance;
        set { _advance = value; RaisePropertyChanged(); }
    }

    public string Apartment
    {
        get => _apartment;
        set { _apartment = value; RaisePropertyChanged(); }
    }

    public string DepositsCode
    {
        get => _depositsCode;
        set { _depositsCode = value; RaisePropertyChanged(); }
    }

    public string DepositsMomo
    {
        get => _depositsMomo;
        set { _depositsMomo = value; RaisePropertyChanged(); }
    }

    public string? Meaning
    {
        get => _meaning;
        set { _meaning = value; RaisePropertyChanged(); }
    }

    public string? Reason
    {
        get => _reason;
        set { _reason = value; RaisePropertyChanged(); }
    }

    public string Message
    {
        get => _message;
        private set { _message = value; RaisePropertyChanged(); }
    }

    public bool IsLocked
    {
        get => _isLocked;
        private set
        {
            _isLocked = value;
            RaisePropertyChanged();
            UnlockCommand.RaiseCanExecuteChanged();
        }
    }

    public SimpleCommand UnlockCommand { get; }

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
        if (DepartmentId == 0)
        {
            Rows.Clear();
            BankColumns.Clear();
            SaveRowAdjustmentsCommand.RaiseCanExecuteChanged();
            return;
        }

        var d = DateOnly.FromDateTime(Date.DateTime);
        BankColumns.Clear();
        foreach (var b in _db.ListBanks(DepartmentId).Where(x => x.Id != 0))
        {
            BankColumns.Add(new BankColumn { Id = b.Id, Name = b.Name });
        }
        var dayEntries = _db.ListDepartmentShiftEntries(DepartmentId, d).ToList();
        decimal Sum(Func<DepartmentShiftEntry, decimal> f) => dayEntries.Sum(f);
        decimal SumN(Func<DepartmentShiftEntry, decimal?> f) => dayEntries.Sum(x => f(x) ?? 0m);

        Rows.Clear();
        var row = new BakeryMonthlyRow(_db, DepartmentId, d)
        {
            DailySales = Sum(x => x.Sales),
            DailyPayouts = Sum(x => x.Payouts),
            Over = Sum(x => x.Over),
            Short = Sum(x => x.Short),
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
        row.SetBankCells(BuildBankCells(d));
        row.LoadAdjustments();
        // Locking for this tab is based on "Daily Extras" adjustments only.
        // Do not lock just because shift entries/bank payments exist (those are from Data Entry).
        var hasAny =
            row.Expenses != 0m ||
            row.ExtraIncome != 0m ||
            row.Stuff != 0m ||
            row.Inhouse != 0m ||
            row.Advance != 0m ||
            row.Apartment != 0m ||
            row.DepositsCode != 0m ||
            row.DepositsMomo != 0m ||
            !string.IsNullOrWhiteSpace(row.Meaning) ||
            !string.IsNullOrWhiteSpace(row.Reason);
        IsLocked = hasAny;
        row.IsLocked = hasAny;
        Rows.Add(row);
        SaveRowAdjustmentsCommand.RaiseCanExecuteChanged();

        if (loadInputsFromRow)
        {
            _expenses = row.Expenses == 0m ? "" : row.Expenses.ToString("0.##");
            _extraIncome = row.ExtraIncome == 0m ? "" : row.ExtraIncome.ToString("0.##");
            _stuff = row.Stuff == 0m ? "" : row.Stuff.ToString("0.##");
            _inhouse = row.Inhouse == 0m ? "" : row.Inhouse.ToString("0.##");
            _advance = row.Advance == 0m ? "" : row.Advance.ToString("0.##");
            _apartment = row.Apartment == 0m ? "" : row.Apartment.ToString("0.##");
            _depositsCode = row.DepositsCode == 0m ? "" : row.DepositsCode.ToString("0.##");
            _depositsMomo = row.DepositsMomo == 0m ? "" : row.DepositsMomo.ToString("0.##");
            _meaning = row.Meaning;
            _reason = row.Reason;
            RaisePropertyChanged(nameof(Expenses));
            RaisePropertyChanged(nameof(ExtraIncome));
            RaisePropertyChanged(nameof(Stuff));
            RaisePropertyChanged(nameof(Inhouse));
            RaisePropertyChanged(nameof(Advance));
            RaisePropertyChanged(nameof(Apartment));
            RaisePropertyChanged(nameof(DepositsCode));
            RaisePropertyChanged(nameof(DepositsMomo));
            RaisePropertyChanged(nameof(Meaning));
            RaisePropertyChanged(nameof(Reason));
        }
        Message = "";
    }

    private IEnumerable<BakeryMonthlyRow.BankCell> BuildBankCells(DateOnly date)
    {
        var banks = BankColumns.ToList();
        var amounts = new Dictionary<long, decimal>();

        foreach (var p in _db.ListShiftBankPayments(DepartmentId, date, 0))
        {
            amounts[p.BankId] = amounts.GetValueOrDefault(p.BankId) + p.Amount;
        }
        foreach (var p in _db.ListShiftBankPayments(DepartmentId, date, 1))
        {
            amounts[p.BankId] = amounts.GetValueOrDefault(p.BankId) + p.Amount;
        }

        foreach (var bank in banks)
        {
            yield return new BakeryMonthlyRow.BankCell
            {
                BankId = bank.Id,
                BankName = bank.Name,
                Amount = amounts.GetValueOrDefault(bank.Id),
            };
        }
    }

    public sealed class BankColumn
    {
        public long Id { get; init; }
        public string Name { get; init; } = "";
    }

    private void SaveRowAdjustments()
    {
        if (Rows.Count == 0) return;
        Rows[0].SaveAdjustmentsCommand.Execute(null);
        Refresh();
    }

    private void SaveAdjustments()
    {
        if (IsLocked)
        {
            Message = "Click Edit to unlock before saving changes.";
            return;
        }
        if (DepartmentId == 0)
        {
            Message = "Select a department first.";
            return;
        }

        var d = DateOnly.FromDateTime(Date.DateTime);
        if (!TryParseMoney(Expenses, out var expenses) ||
            !TryParseMoney(ExtraIncome, out var extraIncome) ||
            !TryParseMoney(Stuff, out var stuff) ||
            !TryParseMoney(Inhouse, out var inhouse) ||
            !TryParseMoney(Advance, out var advance) ||
            !TryParseMoney(Apartment, out var apartment) ||
            !TryParseMoney(DepositsCode, out var depositsCode) ||
            !TryParseMoney(DepositsMomo, out var depositsMomo))
        {
            Message = "Please enter valid numbers (or leave blank).";
            return;
        }

        _db.UpsertDepartmentDayAdjustments(
            DepartmentId,
            d,
            expenses,
            extraIncome,
            stuff,
            inhouse,
            Meaning,
            advance,
            0m,
            apartment,
            Reason,
            depositsCode,
            depositsMomo);

        if (Rows.Count > 0)
        {
            Rows[0].LoadAdjustments();
        }

        Refresh(loadInputsFromRow: false);
        Message = "Saved.";
    }

    private void Unlock()
    {
        ConfirmDialogService.ConfirmUnlockManager(_db, () =>
        {
            IsLocked = false;
            if (Rows.Count > 0) Rows[0].IsLocked = false;
            Message = "Editing enabled.";
        });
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
