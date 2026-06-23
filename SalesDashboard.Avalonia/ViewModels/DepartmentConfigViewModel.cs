using System.Collections.ObjectModel;
using System;
using System.Linq;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace SalesDashboard.Avalonia;

public sealed class DepartmentConfigRow : NotifyBase
{
    private long _id;
    private string _name = "";
    private bool _active = true;

    public long Id
    {
        get => _id;
        set { _id = value; RaisePropertyChanged(); }
    }

    public string Name
    {
        get => _name;
        set { _name = value; RaisePropertyChanged(); }
    }

    public bool Active
    {
        get => _active;
        set { _active = value; RaisePropertyChanged(); }
    }
}

public sealed class DepartmentConfigViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DepartmentConfigRow? _selectedDepartment;
    private BusinessCategory _businessCategory = BusinessCategory.RestaurantCoffee;
    private string _newDepartmentName = "";
    private bool _isFullDay = true;
    private string _message = "";
    private CancellationTokenSource? _messageCts;

    public DepartmentConfigViewModel(SqliteAppDb db)
    {
        _db = db;
        Departments = new ObservableCollection<DepartmentConfigRow>();
        LoadBusinessCategory();
        RefreshCommand = new SimpleCommand(Refresh);
        AddDepartmentCommand = new SimpleCommand(AddDepartment);
        DeleteDepartmentCommand = new SimpleCommand(DeleteDepartment, () => SelectedDepartment is not null);
        SaveDepartmentCommand = new SimpleCommand(SaveDepartment, () => SelectedDepartment is not null);
        SaveDepartmentShiftsCommand = new SimpleCommand(SaveDepartmentShifts, () => SelectedDepartment is not null);
        Refresh();
    }

    public event Action? ConfigurationChanged;

    public ObservableCollection<DepartmentConfigRow> Departments { get; }

    public DepartmentConfigRow? SelectedDepartment
    {
        get => _selectedDepartment;
        set
        {
            _selectedDepartment = value;
            RaisePropertyChanged();
            DeleteDepartmentCommand.RaiseCanExecuteChanged();
            SaveDepartmentCommand.RaiseCanExecuteChanged();
            SaveDepartmentShiftsCommand.RaiseCanExecuteChanged();
            LoadDepartmentShifts();
        }
    }

    public string NewDepartmentName
    {
        get => _newDepartmentName;
        set { _newDepartmentName = value; RaisePropertyChanged(); }
    }

    public bool IsFullDay
    {
        get => _isFullDay;
        set { _isFullDay = value; RaisePropertyChanged(); }
    }

    public bool IsTwoShifts
    {
        get => !_isFullDay;
        set
        {
            if (!AllowTwoShifts && value)
            {
                _isFullDay = true;
                RaisePropertyChanged(nameof(IsFullDay));
                RaisePropertyChanged();
                return;
            }
            _isFullDay = !value;
            RaisePropertyChanged(nameof(IsFullDay));
            RaisePropertyChanged();
        }
    }

    public bool AllowTwoShifts => _businessCategory == BusinessCategory.RestaurantCoffee;
    public string BusinessCategoryText => _businessCategory switch
    {
        BusinessCategory.RestaurantCoffee => "Restaurant & Coffee",
        BusinessCategory.HotelApartment => "Hotel & Apartment",
        BusinessCategory.Shop => "Shop",
        _ => "Restaurant & Coffee",
    };

    public string Message
    {
        get => _message;
        private set { _message = value; RaisePropertyChanged(); }
    }

    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand AddDepartmentCommand { get; }
    public SimpleCommand DeleteDepartmentCommand { get; }
    public SimpleCommand SaveDepartmentCommand { get; }
    public SimpleCommand SaveDepartmentShiftsCommand { get; }

    private void Refresh()
    {
        LoadBusinessCategory();
        Departments.Clear();
        foreach (var d in _db.ListDepartments())
        {
            Departments.Add(new DepartmentConfigRow { Id = d.Id, Name = d.Name, Active = d.Active });
        }
        Message = "";
        ConfigurationChanged?.Invoke();
    }

    private void AddDepartment()
    {
        var name = string.IsNullOrWhiteSpace(NewDepartmentName) ? "New Department" : NewDepartmentName.Trim();
        var id = _db.InsertDepartment(name);
        var row = new DepartmentConfigRow { Id = id, Name = name, Active = true };
        Departments.Add(row);
        SelectedDepartment = row;
        SaveDepartmentShifts();
        NewDepartmentName = "";
        SetTemporaryMessage("Department added.");
        ConfigurationChanged?.Invoke();
    }

    private void DeleteDepartment()
    {
        if (SelectedDepartment is null) return;
        _db.DeleteDepartment(SelectedDepartment.Id);
        Departments.Remove(SelectedDepartment);
        SelectedDepartment = null;
        SetTemporaryMessage("Department deleted.");
        ConfigurationChanged?.Invoke();
    }

    private void SaveDepartment()
    {
        if (SelectedDepartment is null) return;
        _db.UpdateDepartment(SelectedDepartment.Id, (SelectedDepartment.Name ?? "").Trim(), SelectedDepartment.Active);
        SetTemporaryMessage("Department saved.");
        ConfigurationChanged?.Invoke();
    }

    private void LoadDepartmentShifts()
    {
        if (SelectedDepartment is null)
        {
            IsFullDay = true;
            return;
        }

        if (!AllowTwoShifts)
        {
            IsFullDay = true;
            return;
        }

        var defs = _db.ListDepartmentShifts(SelectedDepartment.Id).ToList();
        var s0 = defs.FirstOrDefault(d => d.ShiftIndex == 0);
        var s1 = defs.FirstOrDefault(d => d.ShiftIndex == 1);
        var s1Enabled = s1?.Enabled ?? false;
        IsFullDay = !s1Enabled && string.Equals(s0?.Name ?? "", "Full Day", StringComparison.OrdinalIgnoreCase);
    }

    private void SaveDepartmentShifts()
    {
        if (SelectedDepartment is null) return;
        if (!AllowTwoShifts || IsFullDay)
        {
            _db.UpsertDepartmentShiftDef(SelectedDepartment.Id, 0, "Full Day", enabled: true);
            _db.UpsertDepartmentShiftDef(SelectedDepartment.Id, 1, "PM", enabled: false);
            SetTemporaryMessage("Shifts saved.");
        }
        else
        {
            _db.UpsertDepartmentShiftDef(SelectedDepartment.Id, 0, "AM", enabled: true);
            _db.UpsertDepartmentShiftDef(SelectedDepartment.Id, 1, "PM", enabled: true);
            SetTemporaryMessage("Shifts saved.");
        }
        ConfigurationChanged?.Invoke();
    }

    private void LoadBusinessCategory()
    {
        var stored = _db.GetSetting("business.category");
        if (Enum.TryParse<BusinessCategory>(stored, out var parsed))
        {
            _businessCategory = parsed;
        }
        else
        {
            _businessCategory = BusinessCategory.RestaurantCoffee;
        }

        if (!AllowTwoShifts)
        {
            _isFullDay = true;
        }

        RaisePropertyChanged(nameof(AllowTwoShifts));
        RaisePropertyChanged(nameof(BusinessCategoryText));
        RaisePropertyChanged(nameof(IsFullDay));
        RaisePropertyChanged(nameof(IsTwoShifts));
    }

    private void SetTemporaryMessage(string message, int milliseconds = 3000)
    {
        _messageCts?.Cancel();
        _messageCts?.Dispose();
        _messageCts = new CancellationTokenSource();
        var token = _messageCts.Token;

        Message = message;
        _ = ClearMessageAfterDelayAsync(milliseconds, token);
    }

    private async Task ClearMessageAfterDelayAsync(int milliseconds, CancellationToken token)
    {
        try
        {
            await Task.Delay(milliseconds, token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        Dispatcher.UIThread.Post(() =>
        {
            if (!token.IsCancellationRequested)
                Message = "";
        });
    }
}
