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
    private SqliteAppDb.SupplierRow? _selectedSupplierToAdd;
    private SqliteAppDb.ExtraIncomeSourceRow? _selectedExtraIncomeSourceToAdd;

    public BakeryDailyTableViewModel(SqliteAppDb db)
    {
        _db = db;
        Rows = new ObservableCollection<BakeryMonthlyRow>();
        BankColumns = new ObservableCollection<BankColumn>();
        Suppliers = new ObservableCollection<SqliteAppDb.SupplierRow>();
        ExtraIncomeSources = new ObservableCollection<SqliteAppDb.ExtraIncomeSourceRow>();
        SupplierExpenses = new ObservableCollection<SupplierExpenseItemViewModel>();
        ExtraIncomeItems = new ObservableCollection<ExtraIncomeItemViewModel>();
        RefreshCommand = new SimpleCommand(Refresh);
        SaveAdjustmentsCommand = new SimpleCommand(SaveAdjustments);
        SaveRowAdjustmentsCommand = new SimpleCommand(SaveRowAdjustments, () => Rows.Count > 0);
        AddSelectedSupplierExpenseCommand = new SimpleCommand(AddSelectedSupplierExpense, () => SelectedSupplierToAdd is not null && !IsLocked);
        AddSelectedExtraIncomeCommand = new SimpleCommand(AddSelectedExtraIncome, () => SelectedExtraIncomeSourceToAdd is not null && !IsLocked);
        UnlockCommand = new SimpleCommand(Unlock, () => _isLocked);
        SupplierExpenses.CollectionChanged += (_, e) =>
        {
            if (e.OldItems is not null)
            {
                foreach (var item in e.OldItems.OfType<SupplierExpenseItemViewModel>())
                {
                    item.PropertyChanged -= OnSupplierExpenseChanged;
                }
            }

            if (e.NewItems is not null)
            {
                foreach (var item in e.NewItems.OfType<SupplierExpenseItemViewModel>())
                {
                    item.PropertyChanged += OnSupplierExpenseChanged;
                }
            }

            RaiseExpensesChanged();
            AddSelectedSupplierExpenseCommand.RaiseCanExecuteChanged();
        };
        ExtraIncomeItems.CollectionChanged += (_, e) =>
        {
            if (e.OldItems is not null)
            {
                foreach (var item in e.OldItems.OfType<ExtraIncomeItemViewModel>())
                {
                    item.PropertyChanged -= OnExtraIncomeItemChanged;
                }
            }

            if (e.NewItems is not null)
            {
                foreach (var item in e.NewItems.OfType<ExtraIncomeItemViewModel>())
                {
                    item.PropertyChanged += OnExtraIncomeItemChanged;
                }
            }

            RaiseExtraIncomeChanged();
            AddSelectedExtraIncomeCommand.RaiseCanExecuteChanged();
        };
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
    public ObservableCollection<SqliteAppDb.SupplierRow> Suppliers { get; }
    public ObservableCollection<SqliteAppDb.ExtraIncomeSourceRow> ExtraIncomeSources { get; }
    public ObservableCollection<SupplierExpenseItemViewModel> SupplierExpenses { get; }
    public ObservableCollection<ExtraIncomeItemViewModel> ExtraIncomeItems { get; }
    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SaveAdjustmentsCommand { get; }
    public SimpleCommand SaveRowAdjustmentsCommand { get; }
    public SimpleCommand AddSelectedSupplierExpenseCommand { get; }
    public SimpleCommand AddSelectedExtraIncomeCommand { get; }

    public string Expenses
    {
        get
        {
            var total = SupplierExpenses.Sum(x => x.Amount);
            return total == 0m ? "" : total.ToString("0.##");
        }
    }

    public string ExpensesTotalFormatted
        => SupplierExpenses.Sum(x => x.Amount).ToString("0.##");

    public string ExtraIncome
    {
        get => _extraIncome;
        set { _extraIncome = value; RaisePropertyChanged(); }
    }

    public string ExtraIncomeTotalFormatted
        => ExtraIncomeItems.Sum(x => x.Amount).ToString("0.##");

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
            AddSelectedSupplierExpenseCommand.RaiseCanExecuteChanged();
            AddSelectedExtraIncomeCommand.RaiseCanExecuteChanged();
        }
    }

    private void OnSupplierExpenseChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SupplierExpenseItemViewModel.Amount) or nameof(SupplierExpenseItemViewModel.AmountText))
        {
            RaiseExpensesChanged();
        }
    }

    private void RaiseExpensesChanged()
    {
        RaisePropertyChanged(nameof(Expenses));
        RaisePropertyChanged(nameof(ExpensesTotalFormatted));
    }

    public SimpleCommand UnlockCommand { get; }

    public SqliteAppDb.SupplierRow? SelectedSupplierToAdd
    {
        get => _selectedSupplierToAdd;
        set
        {
            _selectedSupplierToAdd = value;
            RaisePropertyChanged();
            AddSelectedSupplierExpenseCommand.RaiseCanExecuteChanged();
        }
    }

    public IEnumerable<SqliteAppDb.SupplierRow> AvailableSuppliers
        => Suppliers.Where(s => s.Active && SupplierExpenses.All(x => x.SupplierId != s.Id));

    public SqliteAppDb.ExtraIncomeSourceRow? SelectedExtraIncomeSourceToAdd
    {
        get => _selectedExtraIncomeSourceToAdd;
        set
        {
            _selectedExtraIncomeSourceToAdd = value;
            RaisePropertyChanged();
            AddSelectedExtraIncomeCommand.RaiseCanExecuteChanged();
        }
    }

    public IEnumerable<SqliteAppDb.ExtraIncomeSourceRow> AvailableExtraIncomeSources
        => ExtraIncomeSources.Where(s => s.Active && ExtraIncomeItems.All(x => x.SourceId != s.Id));

    private void AddSelectedSupplierExpense()
    {
        var selected = SelectedSupplierToAdd;
        if (selected is null) return;
        if (SupplierExpenses.Any(x => x.SupplierId == selected.Id)) return;

        var row = new SupplierExpenseItemViewModel(selected);
        row.PropertyChanged += (_, __) =>
        {
            RaisePropertyChanged(nameof(Expenses));
            RaisePropertyChanged(nameof(ExpensesTotalFormatted));
        };
        SupplierExpenses.Add(row);
        SelectedSupplierToAdd = null;
        RaisePropertyChanged(nameof(AvailableSuppliers));
        RaisePropertyChanged(nameof(Expenses));
        RaisePropertyChanged(nameof(ExpensesTotalFormatted));
    }

    private void AddSelectedExtraIncome()
    {
        var selected = SelectedExtraIncomeSourceToAdd;
        if (selected is null) return;
        if (ExtraIncomeItems.Any(x => x.SourceId == selected.Id)) return;

        var row = new ExtraIncomeItemViewModel(selected);
        row.PropertyChanged += (_, __) =>
        {
            RaiseExtraIncomeChanged();
        };
        ExtraIncomeItems.Add(row);
        SelectedExtraIncomeSourceToAdd = null;
        RaiseExtraIncomeChanged();
    }

    private void OnExtraIncomeItemChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ExtraIncomeItemViewModel.Amount) or nameof(ExtraIncomeItemViewModel.AmountText) or nameof(ExtraIncomeItemViewModel.Source))
        {
            RaiseExtraIncomeChanged();
        }
    }

    private void RaiseExtraIncomeChanged()
    {
        var total = ExtraIncomeItems.Sum(x => x.Amount);
        _extraIncome = total == 0m ? "" : total.ToString("0.##");
        RaisePropertyChanged(nameof(ExtraIncome));
        RaisePropertyChanged(nameof(ExtraIncomeTotalFormatted));
        RaisePropertyChanged(nameof(AvailableExtraIncomeSources));
        UpdateExtraIncomeCells();
    }

    private void UpdateExtraIncomeCells()
    {
        if (Rows.Count == 0) return;

        var amounts = ExtraIncomeItems
            .GroupBy(x => x.SourceId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));

        Rows[0].SetExtraIncomeCells(ExtraIncomeSources
            .Where(s => s.Id != 0)
            .Select(s => new BakeryMonthlyRow.ExtraIncomeCell
            {
                SourceId = s.Id,
                SourceName = s.Name,
                Amount = amounts.GetValueOrDefault(s.Id),
            }));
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
        if (DepartmentId == 0)
        {
            Rows.Clear();
            BankColumns.Clear();
            SaveRowAdjustmentsCommand.RaiseCanExecuteChanged();
            return;
        }

        var d = DateOnly.FromDateTime(Date.DateTime);

        Suppliers.Clear();
        ExtraIncomeSources.Clear();
        foreach (var s in _db.ListSuppliers(DepartmentId).Where(x => x.Active))
        {
            Suppliers.Add(s);
        }
        RaisePropertyChanged(nameof(AvailableSuppliers));

        foreach (var source in _db.ListExtraIncomeSources(DepartmentId).Where(x => x.Active))
        {
            ExtraIncomeSources.Add(source);
        }
        RaisePropertyChanged(nameof(AvailableExtraIncomeSources));

        SupplierExpenses.Clear();
        foreach (var item in _db.ListDaySupplierExpenses(DepartmentId, d))
        {
            var supplier = Suppliers.FirstOrDefault(x => x.Id == item.SupplierId);
            if (supplier is null) continue;
            var vm = new SupplierExpenseItemViewModel(supplier)
            {
                Amount = item.Amount,
                AmountText = item.Amount == 0m ? "" : item.Amount.ToString("0.##"),
            };
            vm.PropertyChanged += (_, __) =>
            {
                RaisePropertyChanged(nameof(Expenses));
                RaisePropertyChanged(nameof(ExpensesTotalFormatted));
            };
            SupplierExpenses.Add(vm);
        }
        RaisePropertyChanged(nameof(Expenses));
        RaisePropertyChanged(nameof(ExpensesTotalFormatted));
        RaisePropertyChanged(nameof(AvailableSuppliers));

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
        row.SetBankCells(BuildBankCells(d));
        row.LoadAdjustments();
        ExtraIncomeItems.Clear();
        var extraIncomeItems = _db.ListDayExtraIncomeEntries(DepartmentId, d).ToList();
        foreach (var item in extraIncomeItems)
        {
            var source = ExtraIncomeSources.FirstOrDefault(x => x.Id == item.SourceId);
            if (source is null) continue;
            var vm = new ExtraIncomeItemViewModel(source)
            {
                Amount = item.Amount,
                AmountText = item.Amount == 0m ? "" : item.Amount.ToString("0.##"),
            };
            vm.PropertyChanged += (_, __) =>
            {
                RaiseExtraIncomeChanged();
            };
            ExtraIncomeItems.Add(vm);
        }
        RaiseExtraIncomeChanged();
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
        UpdateExtraIncomeCells();
        SaveRowAdjustmentsCommand.RaiseCanExecuteChanged();

        if (loadInputsFromRow)
        {
            _extraIncome = ExtraIncomeItems.Any()
                ? ExtraIncomeTotalFormatted
                : (row.ExtraIncome == 0m ? "" : row.ExtraIncome.ToString("0.##"));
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
            RaisePropertyChanged(nameof(ExtraIncomeTotalFormatted));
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
        var expenses = SupplierExpenses.Sum(x => x.Amount);
        var extraIncomeItems = ExtraIncomeItems
            .Where(x => x.SourceId > 0)
            .Select(x => (x.SourceId, x.Amount))
            .ToList();
        var extraIncome = extraIncomeItems.Count > 0
            ? extraIncomeItems.Sum(x => x.Amount)
            : ParseMoneyOrZero(ExtraIncome);
        // Persist the itemized supplier expenses separately.
        _db.ReplaceDaySupplierExpenses(
            DepartmentId,
            d,
            SupplierExpenses
                .Where(x => x.SupplierId > 0 && x.Amount != 0m)
                .Select(x => (x.SupplierId, x.Amount)));

        _db.ReplaceDayExtraIncomeEntries(DepartmentId, d, extraIncomeItems);

        if (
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
            AddSelectedSupplierExpenseCommand.RaiseCanExecuteChanged();
            Message = "Editing enabled.";
        });
    }

    public sealed class SupplierExpenseItemViewModel : NotifyBase
    {
        private decimal _amount;
        private string _amountText = "";

        public SupplierExpenseItemViewModel(SqliteAppDb.SupplierRow supplier)
        {
            Supplier = supplier;
        }

        public SqliteAppDb.SupplierRow Supplier { get; }
        public long SupplierId => Supplier.Id;
        public string SupplierName => Supplier.Name;

        public decimal Amount
        {
            get => _amount;
            set { _amount = value; RaisePropertyChanged(); }
        }

        public string AmountText
        {
            get => _amountText;
            set
            {
                _amountText = value;
                RaisePropertyChanged();
                if (decimal.TryParse((_amountText ?? "").Trim(), out var parsed))
                {
                    Amount = parsed;
                }
                else if (string.IsNullOrWhiteSpace(_amountText))
                {
                    Amount = 0m;
                }
            }
        }
    }

    public sealed class ExtraIncomeItemViewModel : NotifyBase
    {
        private SqliteAppDb.ExtraIncomeSourceRow? _source;
        private decimal _amount;
        private string _amountText = "";

        public ExtraIncomeItemViewModel(SqliteAppDb.ExtraIncomeSourceRow? source)
        {
            _source = source;
        }

        public SqliteAppDb.ExtraIncomeSourceRow? Source
        {
            get => _source;
            set
            {
                _source = value;
                RaisePropertyChanged();
                RaisePropertyChanged(nameof(SourceId));
                RaisePropertyChanged(nameof(SourceLabel));
                RaisePropertyChanged(nameof(SourceAccountNumber));
            }
        }

        public long SourceId => Source?.Id ?? 0;
        public string SourceLabel => Source?.Name ?? "";
        public string SourceAccountNumber => Source?.AccountNumber ?? "";

        public decimal Amount
        {
            get => _amount;
            set { _amount = value; RaisePropertyChanged(); }
        }

        public string AmountText
        {
            get => _amountText;
            set
            {
                _amountText = value;
                RaisePropertyChanged();
                if (decimal.TryParse((_amountText ?? "").Trim(), out var parsed))
                {
                    Amount = parsed;
                }
                else if (string.IsNullOrWhiteSpace(_amountText))
                {
                    Amount = 0m;
                }
            }
        }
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

    private static decimal ParseMoneyOrZero(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0m;
        return decimal.TryParse(text.Trim(), out var value) ? value : 0m;
    }
}
