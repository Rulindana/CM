using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class DynamicDepartmentEntryViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DateTimeOffset _date = DateTimeOffset.Now;
    private DepartmentConfigRow? _selectedDepartment;
    private string _shift1Name = "Shift 1";
    private string _shift2Name = "Shift 2";
    private bool _hasShift2;
    private bool _hasShift1;
    private string _message = "";

    private string _s1Sales = "";
    private string _s1Payouts = "";
    private string _s1Over = "";
    private string _s1Short = "";
    private string _s1Deposits = "";
    private string _s1Coffee = "";
    private string _s1Visa = "";
    private string _s1Im = "";

    private string _s2Sales = "";
    private string _s2Payouts = "";
    private string _s2Over = "";
    private string _s2Short = "";
    private string _s2Deposits = "";
    private string _s2Coffee = "";
    private string _s2Visa = "";
    private string _s2Im = "";

    private string _expenses = "";
    private string _extraIncome = "";
    private string _stuff = "";
    private string _inhouse = "";
    private string _meaning = "";

    public DynamicDepartmentEntryViewModel(SqliteAppDb db, DepartmentConfigViewModel config)
    {
        _db = db;
        Config = config;
        Departments = config.Departments;
        SavedEntries = new ObservableCollection<DepartmentShiftEntry>();
        SaveCommand = new SimpleCommand(Save);
        RefreshCommand = new SimpleCommand(Refresh);
        Refresh();
    }

    public event Action<DepartmentConfigRow?>? SelectedDepartmentChanged;

    public DepartmentConfigViewModel Config { get; }
    public ObservableCollection<DepartmentConfigRow> Departments { get; }
    public ObservableCollection<DepartmentShiftEntry> SavedEntries { get; }

    public DepartmentConfigRow? SelectedDepartment
    {
        get => _selectedDepartment;
        set
        {
            _selectedDepartment = value;
            RaisePropertyChanged();
            LoadShifts();
            Refresh();
            SelectedDepartmentChanged?.Invoke(_selectedDepartment);
        }
    }

    public DateTimeOffset Date
    {
        get => _date;
        set { _date = value; RaisePropertyChanged(); Refresh(); }
    }

    public string Shift1Name
    {
        get => _shift1Name;
        private set { _shift1Name = value; RaisePropertyChanged(); }
    }

    public string Shift2Name
    {
        get => _shift2Name;
        private set { _shift2Name = value; RaisePropertyChanged(); }
    }

    public bool HasShift2
    {
        get => _hasShift2;
        private set { _hasShift2 = value; RaisePropertyChanged(); }
    }

    public bool HasShift1
    {
        get => _hasShift1;
        private set { _hasShift1 = value; RaisePropertyChanged(); }
    }

    public string Message
    {
        get => _message;
        private set { _message = value; RaisePropertyChanged(); }
    }

    public string S1Sales { get => _s1Sales; set { _s1Sales = value; RaisePropertyChanged(); } }
    public string S1Payouts { get => _s1Payouts; set { _s1Payouts = value; RaisePropertyChanged(); } }
    public string S1Over { get => _s1Over; set { _s1Over = value; RaisePropertyChanged(); } }
    public string S1Short { get => _s1Short; set { _s1Short = value; RaisePropertyChanged(); } }
    public string S1Deposits { get => _s1Deposits; set { _s1Deposits = value; RaisePropertyChanged(); } }
    public string S1Coffee { get => _s1Coffee; set { _s1Coffee = value; RaisePropertyChanged(); } }
    public string S1Visa { get => _s1Visa; set { _s1Visa = value; RaisePropertyChanged(); } }
    public string S1ImBank { get => _s1Im; set { _s1Im = value; RaisePropertyChanged(); } }

    public string S2Sales { get => _s2Sales; set { _s2Sales = value; RaisePropertyChanged(); } }
    public string S2Payouts { get => _s2Payouts; set { _s2Payouts = value; RaisePropertyChanged(); } }
    public string S2Over { get => _s2Over; set { _s2Over = value; RaisePropertyChanged(); } }
    public string S2Short { get => _s2Short; set { _s2Short = value; RaisePropertyChanged(); } }
    public string S2Deposits { get => _s2Deposits; set { _s2Deposits = value; RaisePropertyChanged(); } }
    public string S2Coffee { get => _s2Coffee; set { _s2Coffee = value; RaisePropertyChanged(); } }
    public string S2Visa { get => _s2Visa; set { _s2Visa = value; RaisePropertyChanged(); } }
    public string S2ImBank { get => _s2Im; set { _s2Im = value; RaisePropertyChanged(); } }

    public string Expenses { get => _expenses; set { _expenses = value; RaisePropertyChanged(); } }
    public string ExtraIncome { get => _extraIncome; set { _extraIncome = value; RaisePropertyChanged(); } }
    public string Stuff { get => _stuff; set { _stuff = value; RaisePropertyChanged(); } }
    public string Inhouse { get => _inhouse; set { _inhouse = value; RaisePropertyChanged(); } }
    public string Meaning { get => _meaning; set { _meaning = value; RaisePropertyChanged(); } }

    public SimpleCommand SaveCommand { get; }
    public SimpleCommand RefreshCommand { get; }

    private void LoadShifts()
    {
        Shift1Name = "Shift 1";
        Shift2Name = "Shift 2";
        HasShift1 = false;
        HasShift2 = false;

        if (SelectedDepartment is null) return;
        var defs = _db.ListDepartmentShifts(SelectedDepartment.Id).ToList();
        var d1 = defs.FirstOrDefault(d => d.ShiftIndex == 0);
        var d2 = defs.FirstOrDefault(d => d.ShiftIndex == 1);

        Shift1Name = string.IsNullOrWhiteSpace(d1?.Name) ? "AM" : d1!.Name;
        Shift2Name = string.IsNullOrWhiteSpace(d2?.Name) ? "PM" : d2!.Name;

        // If shift defs are missing, default to enabled (back-compat).
        HasShift1 = d1 is null ? true : d1.Enabled;
        HasShift2 = d2 is null ? true : d2.Enabled;
    }

    private void Save()
    {
        if (SelectedDepartment is null)
        {
            Message = "Select a department first.";
            return;
        }

        var date = DateOnly.FromDateTime(Date.DateTime);
        if (HasShift1)
        {
            _db.UpsertDepartmentShiftEntry(new DepartmentShiftEntry
            {
                DepartmentId = SelectedDepartment.Id,
                Date = date,
                ShiftIndex = 0,
                Sales = ParseMoney(S1Sales),
                Payouts = ParseMoney(S1Payouts),
                Over = ParseMoney(S1Over),
                Short = ParseMoney(S1Short),
                Deposits = ParseMoney(S1Deposits),
                Coffee = ParseMoney(S1Coffee),
                Visa = ParseMoney(S1Visa),
                ImBank = ParseNullableMoney(S1ImBank),
                Bpr = null,
                Equity = null,
                Expenses = ParseMoney(Expenses),
                ExtraIncome = ParseMoney(ExtraIncome),
                Stuff = ParseMoney(Stuff),
                Inhouse = ParseMoney(Inhouse),
                Meaning = string.IsNullOrWhiteSpace(Meaning) ? null : Meaning.Trim(),
            });
        }

        if (HasShift2)
        {
            _db.UpsertDepartmentShiftEntry(new DepartmentShiftEntry
            {
                DepartmentId = SelectedDepartment.Id,
                Date = date,
                ShiftIndex = 1,
                Sales = ParseMoney(S2Sales),
                Payouts = ParseMoney(S2Payouts),
                Over = ParseMoney(S2Over),
                Short = ParseMoney(S2Short),
                Deposits = ParseMoney(S2Deposits),
                Coffee = ParseMoney(S2Coffee),
                Visa = ParseMoney(S2Visa),
                ImBank = ParseNullableMoney(S2ImBank),
                Bpr = null,
                Equity = null,
                Expenses = ParseMoney(Expenses),
                ExtraIncome = ParseMoney(ExtraIncome),
                Stuff = ParseMoney(Stuff),
                Inhouse = ParseMoney(Inhouse),
                Meaning = string.IsNullOrWhiteSpace(Meaning) ? null : Meaning.Trim(),
            });
        }

        Message = "Saved.";
        ClearInputs();
        Refresh();
    }

    private void Refresh()
    {
        SavedEntries.Clear();
        if (SelectedDepartment is null) return;
        var date = DateOnly.FromDateTime(Date.DateTime);
        foreach (var e in _db.ListDepartmentShiftEntries(SelectedDepartment.Id, date))
        {
            SavedEntries.Add(e);
        }
    }

    private static decimal ParseMoney(string raw)
    {
        var trimmed = (raw ?? "").Trim().Replace(",", "");
        return decimal.TryParse(trimmed, out var value) ? value : 0m;
    }

    private static decimal? ParseNullableMoney(string raw)
    {
        var trimmed = (raw ?? "").Trim().Replace(",", "");
        if (trimmed.Length == 0) return null;
        return decimal.TryParse(trimmed, out var value) ? value : null;
    }

    private void ClearInputs()
    {
        S1Sales = "";
        S1Payouts = "";
        S1Over = "";
        S1Short = "";
        S1Deposits = "";
        S1Coffee = "";
        S1Visa = "";
        S1ImBank = "";

        S2Sales = "";
        S2Payouts = "";
        S2Over = "";
        S2Short = "";
        S2Deposits = "";
        S2Coffee = "";
        S2Visa = "";
        S2ImBank = "";

        Expenses = "";
        ExtraIncome = "";
        Stuff = "";
        Inhouse = "";
        Meaning = "";
    }
}
