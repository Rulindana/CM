using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class CafeAmPmViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DateTimeOffset _date = DateTimeOffset.Now;
    private string _amSales = "";
    private string _amPayouts = "";
    private string _amOver = "";
    private string _amShort = "";
    private string _amAmafiInkoko = "";
    private string _amVubaVubaNetReceived = "";
    private string _amVisaBk = "";
    private string _amEquity = "";
    private string _amBpr = "";
    private string _amDelivery = "";
    private string _amDeposits = "";

    private string _pmSales = "";
    private string _pmPayouts = "";
    private string _pmOver = "";
    private string _pmShort = "";
    private string _pmAmafiInkoko = "";
    private string _pmVubaVubaNetReceived = "";
    private string _pmVisaBk = "";
    private string _pmEquity = "";
    private string _pmBpr = "";
    private string _pmDelivery = "";
    private string _pmDeposits = "";

    private bool _canEdit;
    private string _message = "";
    private bool _isLocked;
    private bool _editingUnlocked;

    public CafeAmPmViewModel(SqliteAppDb db)
    {
        _db = db;
        Entries = new ObservableCollection<ShiftEntry>();
        MatrixRows = new ObservableCollection<DailyMatrixRow>();
        SaveDayCommand = new SimpleCommand(SaveDay, () => CanEdit);
        RefreshDayCommand = new SimpleCommand(RefreshDay);
        UnlockCommand = new SimpleCommand(Unlock, () => CanEdit && IsLocked);
    }

    public DateTimeOffset Date
    {
        get => _date;
        set
        {
            if (_date == value) return;
            _date = value;
            _editingUnlocked = false;
            RaisePropertyChanged();
            RefreshDay();
        }
    }

    public string AmSales { get => _amSales; set { _amSales = value; RaisePropertyChanged(); } }
    public string AmPayouts { get => _amPayouts; set { _amPayouts = value; RaisePropertyChanged(); } }
    public string AmOver { get => _amOver; set { _amOver = value; RaisePropertyChanged(); } }
    public string AmShort { get => _amShort; set { _amShort = value; RaisePropertyChanged(); } }
    public string AmAmafiInkoko { get => _amAmafiInkoko; set { _amAmafiInkoko = value; RaisePropertyChanged(); } }
    public string AmVubaVubaNetReceived { get => _amVubaVubaNetReceived; set { _amVubaVubaNetReceived = value; RaisePropertyChanged(); } }
    public string AmVisaBk { get => _amVisaBk; set { _amVisaBk = value; RaisePropertyChanged(); } }
    public string AmEquity { get => _amEquity; set { _amEquity = value; RaisePropertyChanged(); } }
    public string AmBpr { get => _amBpr; set { _amBpr = value; RaisePropertyChanged(); } }
    public string AmDelivery { get => _amDelivery; set { _amDelivery = value; RaisePropertyChanged(); } }
    public string AmDeposits { get => _amDeposits; set { _amDeposits = value; RaisePropertyChanged(); } }

    public string PmSales { get => _pmSales; set { _pmSales = value; RaisePropertyChanged(); } }
    public string PmPayouts { get => _pmPayouts; set { _pmPayouts = value; RaisePropertyChanged(); } }
    public string PmOver { get => _pmOver; set { _pmOver = value; RaisePropertyChanged(); } }
    public string PmShort { get => _pmShort; set { _pmShort = value; RaisePropertyChanged(); } }
    public string PmAmafiInkoko { get => _pmAmafiInkoko; set { _pmAmafiInkoko = value; RaisePropertyChanged(); } }
    public string PmVubaVubaNetReceived { get => _pmVubaVubaNetReceived; set { _pmVubaVubaNetReceived = value; RaisePropertyChanged(); } }
    public string PmVisaBk { get => _pmVisaBk; set { _pmVisaBk = value; RaisePropertyChanged(); } }
    public string PmEquity { get => _pmEquity; set { _pmEquity = value; RaisePropertyChanged(); } }
    public string PmBpr { get => _pmBpr; set { _pmBpr = value; RaisePropertyChanged(); } }
    public string PmDelivery { get => _pmDelivery; set { _pmDelivery = value; RaisePropertyChanged(); } }
    public string PmDeposits { get => _pmDeposits; set { _pmDeposits = value; RaisePropertyChanged(); } }

    public ObservableCollection<ShiftEntry> Entries { get; }
    public ObservableCollection<DailyMatrixRow> MatrixRows { get; }
    public SimpleCommand SaveDayCommand { get; }
    public SimpleCommand RefreshDayCommand { get; }
    public event Action<DateTimeOffset>? DaySaved;

    public bool CanEdit
    {
        get => _canEdit;
        set
        {
            _canEdit = value;
            RaisePropertyChanged();
            SaveDayCommand.RaiseCanExecuteChanged();
        }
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
    public bool HasSavedData { get; private set; }

    private void SaveDay()
    {
        ConfirmDialogService.ConfirmSave(SaveDayCore);
    }

    private void SaveDayCore()
    {
        if (IsLocked)
        {
            Message = "Click Edit to unlock before saving changes.";
            return;
        }
        var savedAny = false;
        savedAny |= SaveShiftIfHasInput(ShiftType.AM);
        savedAny |= SaveShiftIfHasInput(ShiftType.PM);

        if (!savedAny)
        {
            Message = "Nothing to save (AM and PM are empty).";
            return;
        }

        RefreshDay();
        DaySaved?.Invoke(Date);
        _editingUnlocked = false;
        IsLocked = true;
        Message = "Saved.";
    }

    private void Unlock()
    {
        ConfirmDialogService.ConfirmUnlockManager(_db, () =>
        {
            _editingUnlocked = true;
            IsLocked = false;
            Message = "Editing enabled.";
        });
    }

    private bool SaveShiftIfHasInput(ShiftType shiftType)
    {
        bool HasText(string s) => !string.IsNullOrWhiteSpace(s);

        if (shiftType == ShiftType.AM)
        {
            var hasAny =
                HasText(AmSales) || HasText(AmPayouts) || HasText(AmOver) || HasText(AmShort) ||
                HasText(AmAmafiInkoko) || HasText(AmVubaVubaNetReceived) || HasText(AmVisaBk) ||
                HasText(AmEquity) || HasText(AmBpr) || HasText(AmDelivery) || HasText(AmDeposits);
            if (!hasAny) return false;
            SaveShift(ShiftType.AM);
            return true;
        }

        var hasAnyPm =
            HasText(PmSales) || HasText(PmPayouts) || HasText(PmOver) || HasText(PmShort) ||
            HasText(PmAmafiInkoko) || HasText(PmVubaVubaNetReceived) || HasText(PmVisaBk) ||
            HasText(PmEquity) || HasText(PmBpr) || HasText(PmDelivery) || HasText(PmDeposits);
        if (!hasAnyPm) return false;
        SaveShift(ShiftType.PM);
        return true;
    }

    private void SaveShift(ShiftType shiftType)
    {
        var date = DateOnly.FromDateTime(Date.DateTime);
        var (salesRaw, payoutsRaw, overRaw, shortRaw, amafiRaw, vubaRaw, visaRaw, equityRaw, bprRaw, deliveryRaw, depositsRaw) =
            shiftType == ShiftType.AM
                ? (AmSales, AmPayouts, AmOver, AmShort, AmAmafiInkoko, AmVubaVubaNetReceived, AmVisaBk, AmEquity, AmBpr, AmDelivery, AmDeposits)
                : (PmSales, PmPayouts, PmOver, PmShort, PmAmafiInkoko, PmVubaVubaNetReceived, PmVisaBk, PmEquity, PmBpr, PmDelivery, PmDeposits);

        var sales = ParseMoney(salesRaw);
        var payouts = ParseMoney(payoutsRaw);
        var over = ParseMoney(overRaw);
        var @short = ParseMoney(shortRaw);
        var visa = ParseMoney(visaRaw);

        var entry = new ShiftEntry
        {
            Department = Department.Cafe,
            Date = date,
            Shift = shiftType,
            Sales = sales,
            Payouts = payouts,
            Opening = 0m,
            Over = over,
            Short = @short,
            AmafiInkoko = ParseMoneyNullable(amafiRaw),
            VubaVubaNetReceived = ParseMoneyNullable(vubaRaw),
            Visa = visa, // VISA BK
            Equity = ParseMoneyNullable(equityRaw),
            Bpr = ParseMoneyNullable(bprRaw),
            Delivery = ParseMoney(deliveryRaw),
            Deposits = ParseMoney(depositsRaw),
            // Inhouse is managed through the daily adjustment path so the weekly report does not
            // double-count the same money from both shift entries and day adjustments.
            Inhouse = 0m,
            Coffee = 0m,
        };

        _db.UpsertShiftEntry(entry);
    }

    private void ClearInputs()
    {
        AmSales = AmPayouts = AmOver = AmShort = AmAmafiInkoko = AmVubaVubaNetReceived = AmVisaBk = AmEquity = AmBpr = AmDelivery = AmDeposits = "";
        PmSales = PmPayouts = PmOver = PmShort = PmAmafiInkoko = PmVubaVubaNetReceived = PmVisaBk = PmEquity = PmBpr = PmDelivery = PmDeposits = "";
    }

    private void RefreshDay()
    {
        var date = DateOnly.FromDateTime(Date.DateTime);
        var shifts = _db.ListShiftEntries(Department.Cafe, date);

        Entries.Clear();
        foreach (var s in shifts) Entries.Add(s);
        HasSavedData = Entries.Any(x => !IsEmpty(x));
        RaisePropertyChanged(nameof(HasSavedData));
        IsLocked = HasSavedData && !_editingUnlocked;
        if (!HasSavedData)
        {
            _editingUnlocked = false;
            IsLocked = false;
        }

        var am = shifts.FirstOrDefault(x => x.Shift == ShiftType.AM);
        var pm = shifts.FirstOrDefault(x => x.Shift == ShiftType.PM);

        MatrixRows.Clear();
        Add("Sales", am?.Sales, pm?.Sales);
        Add("Payouts", am?.Payouts, pm?.Payouts);
        Add("Over", am?.Over, pm?.Over);
        Add("Short", am?.Short, pm?.Short);
        Add("AMAFI / INKOKO", am?.AmafiInkoko, pm?.AmafiInkoko);
        Add("VubaVuba (Net)", am?.VubaVubaNetReceived, pm?.VubaVubaNetReceived);
        Add("VISA BK", am?.Visa, pm?.Visa);
        Add("Equity", am?.Equity, pm?.Equity);
        Add("BPR", am?.Bpr, pm?.Bpr);
        Add("Delivery", am?.Delivery, pm?.Delivery);
        Add("Deposits", am?.Deposits, pm?.Deposits);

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

    private static bool IsEmpty(ShiftEntry entry)
    {
        if (entry.Sales != 0m) return false;
        if (entry.Payouts != 0m) return false;
        if (entry.Opening != 0m) return false;
        if (entry.Over != 0m) return false;
        if (entry.Short != 0m) return false;
        if (entry.Deposits != 0m) return false;
        if (entry.Delivery != 0m) return false;
        if (entry.Coffee != 0m) return false;
        if (entry.Visa != 0m) return false;
        if ((entry.Equity ?? 0m) != 0m) return false;
        if ((entry.Bpr ?? 0m) != 0m) return false;
        if ((entry.ImBank ?? 0m) != 0m) return false;
        if ((entry.AmafiInkoko ?? 0m) != 0m) return false;
        if ((entry.VubaVubaNetReceived ?? 0m) != 0m) return false;
        return true;
    }

    private static decimal ParseMoney(string raw)
    {
        var trimmed = (raw ?? "").Trim().Replace(",", "");
        return decimal.TryParse(trimmed, out var value) ? value : 0m;
    }

    private static decimal? ParseMoneyNullable(string raw)
    {
        var trimmed = (raw ?? "").Trim().Replace(",", "");
        return decimal.TryParse(trimmed, out var value) ? value : null;
    }
}
