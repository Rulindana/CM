using System.Collections.ObjectModel;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class PartnersViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private long _departmentId;
    private string _newPartnerName = "";
    private string _newPartnerPhone = "";
    private string _newDiscountPercent = "";
    private SqliteAppDb.PartnerRow? _selectedPartner;
    private string _message = "";
    private bool _isLocked;

    public event Action? PartnersChanged;

    public PartnersViewModel(SqliteAppDb db)
    {
        _db = db;
        Partners = new ObservableCollection<SqliteAppDb.PartnerRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        AddCommand = new SimpleCommand(Add);
        AddRowCommand = new SimpleCommand(AddRow);
        UnlockCommand = new SimpleCommand(Unlock, () => IsLocked);
        DeleteSelectedCommand = new SimpleCommand(DeleteSelected, () => SelectedPartner is not null);
        SaveSelectedCommand = new SimpleCommand(SaveSelected, () => SelectedPartner is not null);
        SaveAllCommand = new SimpleCommand(SaveAll);
        IsLocked = true;
        Refresh();
    }

    public ObservableCollection<SqliteAppDb.PartnerRow> Partners { get; }

    public long DepartmentId
    {
        get => _departmentId;
        set
        {
            if (_departmentId == value) return;
            _departmentId = value;
            RaisePropertyChanged();
            Refresh();
        }
    }

    public string NewPartnerName
    {
        get => _newPartnerName;
        set { _newPartnerName = value; RaisePropertyChanged(); }
    }

    public string NewPartnerPhone
    {
        get => _newPartnerPhone;
        set { _newPartnerPhone = value; RaisePropertyChanged(); }
    }

    public string NewDiscountPercent
    {
        get => _newDiscountPercent;
        set { _newDiscountPercent = value; RaisePropertyChanged(); }
    }

    public SqliteAppDb.PartnerRow? SelectedPartner
    {
        get => _selectedPartner;
        set
        {
            _selectedPartner = value;
            RaisePropertyChanged();
            DeleteSelectedCommand.RaiseCanExecuteChanged();
            SaveSelectedCommand.RaiseCanExecuteChanged();
        }
    }

    public string Message
    {
        get => _message;
        private set { _message = value; RaisePropertyChanged(); }
    }

    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand AddCommand { get; }
    public SimpleCommand AddRowCommand { get; }
    public SimpleCommand UnlockCommand { get; }
    public SimpleCommand DeleteSelectedCommand { get; }
    public SimpleCommand SaveSelectedCommand { get; }
    public SimpleCommand SaveAllCommand { get; }

    public bool IsLocked
    {
        get => _isLocked;
        private set
        {
            if (_isLocked == value) return;
            _isLocked = value;
            RaisePropertyChanged();
            UnlockCommand.RaiseCanExecuteChanged();
        }
    }

    private void Refresh()
    {
        Partners.Clear();
        if (DepartmentId != 0)
        {
            var display = 1;
            foreach (var p in _db.ListPartners(DepartmentId))
            {
                p.DisplayId = display++;
                Partners.Add(p);
            }
        }

        var hasSavedRows = Partners.Any(x => x.Id != 0);
        Partners.Add(new SqliteAppDb.PartnerRow
        {
            DisplayId = Partners.Count + 1,
            Id = 0,
            DepartmentId = DepartmentId,
            Name = "",
            Phone = "",
            DiscountPercent = 0m,
            Active = true,
        });

        IsLocked = hasSavedRows;
        Message = "";
        PartnersChanged?.Invoke();
    }

    private void Unlock()
    {
        ConfirmDialogService.ConfirmUnlockManager(_db, () =>
        {
            IsLocked = false;
            Message = "Editing enabled.";
        });
    }

    private void AddRow()
    {
        var row = new SqliteAppDb.PartnerRow
        {
            DisplayId = Partners.Count + 1,
            Id = 0,
            DepartmentId = DepartmentId,
            Name = "",
            Phone = "",
            DiscountPercent = 0m,
            Active = true,
        };
        Partners.Add(row);
        SelectedPartner = row;
        Message = "";
    }

    private static decimal ParsePercent(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0m;
        if (!decimal.TryParse(raw.Trim().Replace("%", ""), out var value)) return 0m;
        if (value < 0m) value = 0m;
        if (value > 100m) value = 100m;
        return value;
    }

    private void Add()
    {
        if (IsLocked) return;
        if (DepartmentId == 0) return;
        var name = (NewPartnerName ?? "").Trim();
        if (name.Length == 0)
        {
            Message = "";
            return;
        }

        var staged = new SqliteAppDb.PartnerRow
        {
            Id = 0,
            DepartmentId = DepartmentId,
            Name = name,
            Phone = NewPartnerPhone,
            DiscountPercent = ParsePercent(NewDiscountPercent),
            Active = true,
        };

        var insertIndex = Math.Max(0, Partners.Count - 1);
        Partners.Insert(insertIndex, staged);
        ResequenceDisplayIds();
        SelectedPartner = staged;

        NewPartnerName = "";
        NewPartnerPhone = "";
        NewDiscountPercent = "";
        Message = "Added. Click Save to persist.";
        PartnersChanged?.Invoke();
    }

    private void ResequenceDisplayIds()
    {
        for (var i = 0; i < Partners.Count; i++)
        {
            Partners[i].DisplayId = i + 1;
        }
    }

    private void SaveSelected()
    {
        if (IsLocked) return;
        if (SelectedPartner is null) return;

        ConfirmDialogService.ConfirmSave(() =>
        {
            if (SelectedPartner.Id == 0)
            {
                _db.InsertPartner(DepartmentId, SelectedPartner.Name, SelectedPartner.Phone, SelectedPartner.DiscountPercent);
            }
            else
            {
                _db.UpdatePartner(SelectedPartner.Id, DepartmentId, SelectedPartner.Name, SelectedPartner.Phone, SelectedPartner.DiscountPercent, SelectedPartner.Active);
            }

            _db.BackfillPartnerPercentagesOut();
            Refresh();
            IsLocked = true;
            Message = "Saved.";
            PartnersChanged?.Invoke();
        });
    }

    private void SaveAll()
    {
        if (IsLocked) return;

        ConfirmDialogService.ConfirmSave(() =>
        {
            foreach (var row in Partners)
            {
                if (row.Id == 0 && string.IsNullOrWhiteSpace(row.Name)) continue;

                if (row.Id == 0)
                {
                    _db.InsertPartner(DepartmentId, row.Name, row.Phone, row.DiscountPercent);
                }
                else
                {
                    _db.UpdatePartner(row.Id, DepartmentId, row.Name, row.Phone, row.DiscountPercent, row.Active);
                }
            }

            _db.BackfillPartnerPercentagesOut();
            Refresh();
            IsLocked = true;
            Message = "Saved.";
            PartnersChanged?.Invoke();
        });
    }

    private void DeleteSelected()
    {
        if (SelectedPartner is null) return;
        if (SelectedPartner.Id == 0)
        {
            Partners.Remove(SelectedPartner);
            SelectedPartner = null;
            Message = "Removed.";
            return;
        }

        _db.DeletePartner(SelectedPartner.Id);
        SelectedPartner = null;
        Refresh();
        Message = "Deleted.";
        PartnersChanged?.Invoke();
    }
}

