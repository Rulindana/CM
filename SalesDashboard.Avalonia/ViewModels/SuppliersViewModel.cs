using System.Collections.ObjectModel;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class SuppliersViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private long _departmentId;
    private string _newSupplierName = "";
    private string _newSupplierPhone = "";
    private string _newSupplierNid = "";
    private string _newSupplierBankName = "";
    private string _newSupplierAccountNumber = "";
    private SqliteAppDb.SupplierRow? _selectedSupplier;
    private string _message = "";
    private bool _isLocked;

    public SuppliersViewModel(SqliteAppDb db)
    {
        _db = db;
        Suppliers = new ObservableCollection<SqliteAppDb.SupplierRow>();
        BankOptions = new ObservableCollection<string>();
        RefreshCommand = new SimpleCommand(Refresh);
        AddCommand = new SimpleCommand(Add);
        AddRowCommand = new SimpleCommand(AddRow);
        UnlockCommand = new SimpleCommand(Unlock, () => IsLocked);
        DeleteSelectedCommand = new SimpleCommand(DeleteSelected, () => SelectedSupplier is not null);
        SaveSelectedCommand = new SimpleCommand(SaveSelected, () => SelectedSupplier is not null);
        SaveAllCommand = new SimpleCommand(SaveAll, () => !IsLocked);
        IsLocked = true;
        Refresh();
    }

    public ObservableCollection<SqliteAppDb.SupplierRow> Suppliers { get; }
    public ObservableCollection<string> BankOptions { get; }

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

    public string NewSupplierName
    {
        get => _newSupplierName;
        set { _newSupplierName = value; RaisePropertyChanged(); }
    }

    public string NewSupplierPhone
    {
        get => _newSupplierPhone;
        set { _newSupplierPhone = value; RaisePropertyChanged(); }
    }

    public string NewSupplierNid
    {
        get => _newSupplierNid;
        set { _newSupplierNid = value; RaisePropertyChanged(); }
    }

    public string NewSupplierBankName
    {
        get => _newSupplierBankName;
        set { _newSupplierBankName = value; RaisePropertyChanged(); }
    }

    public string NewSupplierAccountNumber
    {
        get => _newSupplierAccountNumber;
        set { _newSupplierAccountNumber = value; RaisePropertyChanged(); }
    }

    public SqliteAppDb.SupplierRow? SelectedSupplier
    {
        get => _selectedSupplier;
        set
        {
            _selectedSupplier = value;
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
            SaveAllCommand.RaiseCanExecuteChanged();
        }
    }

    private void Refresh()
    {
        Suppliers.Clear();
        if (DepartmentId != 0)
        {
            var display = 1;
            foreach (var s in _db.ListSuppliers(DepartmentId))
            {
                s.DisplayId = display++;
                Suppliers.Add(s);
            }
        }
	        var hasSavedRows = Suppliers.Any(x => x.Id != 0);
	        // Always keep a blank row at the bottom (Excel-like entry).
	        Suppliers.Add(new SqliteAppDb.SupplierRow
	        {
	            DisplayId = Suppliers.Count + 1,
	            Id = 0,
	            DepartmentId = DepartmentId,
	            Name = "",
            Phone = "",
            Nid = "",
            BankName = "",
            AccountNumber = "",
            Active = true,
        });

        BankOptions.Clear();
        var bankNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (DepartmentId != 0)
        {
            foreach (var b in _db.ListBanks(DepartmentId))
            {
                if (string.IsNullOrWhiteSpace(b.Name)) continue;
                bankNames.Add(b.Name.Trim());
            }
        }

        // Ensure any previously-saved supplier bank name is still selectable even if not in Banks.
        foreach (var s in Suppliers)
        {
            if (string.IsNullOrWhiteSpace(s.BankName)) continue;
            bankNames.Add(s.BankName.Trim());
        }

        foreach (var name in bankNames.OrderBy(x => x))
        {
            BankOptions.Add(name);
        }

        // Normalize saved values so the ComboBox SelectedItem matches the options (case/spacing).
        var canonical = BankOptions.ToDictionary(x => x.Trim(), x => x, StringComparer.OrdinalIgnoreCase);
        foreach (var s in Suppliers)
        {
            if (string.IsNullOrWhiteSpace(s.BankName)) continue;
            var trimmed = s.BankName.Trim();
            if (canonical.TryGetValue(trimmed, out var normalized))
            {
                s.BankName = normalized;
            }
        }

        IsLocked = hasSavedRows;
        Message = "";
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
	        var row = new SqliteAppDb.SupplierRow
	        {
	            DisplayId = Suppliers.Count + 1,
	            Id = 0,
	            Name = "",
	            Phone = "",
            Nid = "",
            BankName = "",
            AccountNumber = "",
            Active = true,
        };
        Suppliers.Add(row);
        SelectedSupplier = row;
        Message = "";
    }

    private void Add()
    {
        if (IsLocked) return;
        if (DepartmentId == 0) return;
        var name = (NewSupplierName ?? "").Trim();
        if (name.Length == 0)
        {
            Message = "";
            return;
        }

        // Stage into the table; persist on Save/Save All.
        var staged = new SqliteAppDb.SupplierRow
        {
            Id = 0,
            DepartmentId = DepartmentId,
            Name = name,
            Phone = NewSupplierPhone,
            Nid = NewSupplierNid,
            BankName = NewSupplierBankName,
            AccountNumber = NewSupplierAccountNumber,
            Active = true,
        };

        var insertIndex = Math.Max(0, Suppliers.Count - 1);
        Suppliers.Insert(insertIndex, staged);
        ResequenceDisplayIds();
        SelectedSupplier = staged;

        NewSupplierName = "";
        NewSupplierPhone = "";
        NewSupplierNid = "";
        NewSupplierBankName = "";
        NewSupplierAccountNumber = "";

        // Ensure staged bank names are selectable.
        RebuildBankOptions();

        Message = "Added. Click Save to persist.";
    }

    private void ResequenceDisplayIds()
    {
        for (var i = 0; i < Suppliers.Count; i++)
        {
            Suppliers[i].DisplayId = i + 1;
        }
    }

    private void RebuildBankOptions()
    {
        BankOptions.Clear();
        var bankNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (DepartmentId != 0)
        {
            foreach (var b in _db.ListBanks(DepartmentId))
            {
                if (string.IsNullOrWhiteSpace(b.Name)) continue;
                bankNames.Add(b.Name.Trim());
            }
        }

        foreach (var s in Suppliers)
        {
            if (string.IsNullOrWhiteSpace(s.BankName)) continue;
            bankNames.Add(s.BankName.Trim());
        }

        foreach (var value in bankNames.OrderBy(x => x))
        {
            BankOptions.Add(value);
        }
    }

    private void SaveSelected()
    {
        if (IsLocked) return;
        if (SelectedSupplier is null) return;
        ConfirmDialogService.ConfirmSave(() =>
        {
            if (SelectedSupplier.Id == 0)
            {
                _db.InsertSupplier(DepartmentId, SelectedSupplier.Name, SelectedSupplier.Phone, SelectedSupplier.Nid, SelectedSupplier.BankName, SelectedSupplier.AccountNumber);
            }
            else
            {
                _db.UpdateSupplier(
                    SelectedSupplier.Id,
                    DepartmentId,
                    SelectedSupplier.Name,
                    SelectedSupplier.Phone,
                    SelectedSupplier.Nid,
                    SelectedSupplier.BankName,
                    SelectedSupplier.AccountNumber,
                    SelectedSupplier.Active);
            }
            Refresh();
            IsLocked = true;
            Message = "Saved.";
        });
    }

    private void SaveAll()
    {
        if (IsLocked) return;
        if (DepartmentId == 0)
        {
            Message = "Select a department first.";
            return;
        }

        var rowsToSave = Suppliers
            .Where(x => x.Id != 0 || !string.IsNullOrWhiteSpace(x.Name))
            .ToList();

        if (rowsToSave.Count == 0)
        {
            Message = "Nothing to save.";
            return;
        }

        ConfirmDialogService.ConfirmSave(() =>
        {
            foreach (var row in rowsToSave)
            {
                var name = (row.Name ?? "").Trim();
                if (name.Length == 0) continue;

                if (row.Id == 0)
                {
                    _db.InsertSupplier(DepartmentId, name, row.Phone, row.Nid, row.BankName, row.AccountNumber);
                }
                else
                {
                    _db.UpdateSupplier(
                        row.Id,
                        DepartmentId,
                        name,
                        row.Phone,
                        row.Nid,
                        row.BankName,
                        row.AccountNumber,
                        row.Active);
                }
            }

            Refresh();
            IsLocked = true;
            Message = "Saved.";
        });
    }

    private void DeleteSelected()
    {
        if (SelectedSupplier is null) return;
        if (SelectedSupplier.Id == 0)
        {
            Suppliers.Remove(SelectedSupplier);
            SelectedSupplier = null;
            Message = "Removed.";
            return;
        }

        _db.DeleteSupplier(SelectedSupplier.Id);
        SelectedSupplier = null;
        Refresh();
        Message = "Deleted.";
    }
}
