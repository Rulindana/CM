using System.Collections.ObjectModel;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class BanksViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private long _departmentId;
    private string _newBankName = "";
    private string _newAccountNumber = "";
    private SqliteAppDb.BankRow? _selectedBank;
    private string _message = "";
	    private bool _isLocked;
	    public event Action? BanksChanged;

    public BanksViewModel(SqliteAppDb db)
    {
        _db = db;
        Banks = new ObservableCollection<SqliteAppDb.BankRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        AddCommand = new SimpleCommand(Add);
        AddRowCommand = new SimpleCommand(AddRow);
        UnlockCommand = new SimpleCommand(Unlock, () => IsLocked);
        DeleteSelectedCommand = new SimpleCommand(DeleteSelected, () => SelectedBank is not null);
        SaveSelectedCommand = new SimpleCommand(SaveSelected, () => SelectedBank is not null);
        SaveAllCommand = new SimpleCommand(SaveAll);
        IsLocked = true;
        Refresh();
    }

    public ObservableCollection<SqliteAppDb.BankRow> Banks { get; }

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

    public string NewBankName
    {
        get => _newBankName;
        set { _newBankName = value; RaisePropertyChanged(); }
    }

    public string NewAccountNumber
    {
        get => _newAccountNumber;
        set { _newAccountNumber = value; RaisePropertyChanged(); }
    }

    public SqliteAppDb.BankRow? SelectedBank
    {
        get => _selectedBank;
        set
        {
            _selectedBank = value;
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
	        Banks.Clear();
	        if (DepartmentId != 0)
	        {
	            var display = 1;
	            foreach (var b in _db.ListBanks(DepartmentId))
	            {
	                b.DisplayId = display++;
	                Banks.Add(b);
	            }
	        }
	        var hasSavedRows = Banks.Any(x => x.Id != 0);
	        // Always keep a blank row at the bottom (Excel-like entry).
	        Banks.Add(new SqliteAppDb.BankRow
	        {
	            DisplayId = Banks.Count + 1,
	            Id = 0,
	            DepartmentId = DepartmentId,
	            Name = "",
	            AccountNumber = "",
	            Active = true,
	        });
	        IsLocked = hasSavedRows;
	        Message = "";
	        BanksChanged?.Invoke();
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
	        var row = new SqliteAppDb.BankRow
	        {
	            DisplayId = Banks.Count + 1,
	            Id = 0,
	            Name = "",
	            AccountNumber = "",
	            Active = true,
	        };
        Banks.Add(row);
        SelectedBank = row;
        Message = "";
    }

	    private void Add()
	    {
        if (IsLocked) return;
        if (DepartmentId == 0) return;
        var name = (NewBankName ?? "").Trim();
        if (name.Length == 0)
        {
            Message = "";
            return;
        }

	        // Stage into the table; persist on Save/Save All.
	        var staged = new SqliteAppDb.BankRow
	        {
	            Id = 0,
	            DepartmentId = DepartmentId,
	            Name = name,
	            AccountNumber = NewAccountNumber,
	            Active = true,
	        };

	        var insertIndex = Math.Max(0, Banks.Count - 1);
	        Banks.Insert(insertIndex, staged);
	        ResequenceDisplayIds();
	        SelectedBank = staged;

	        NewBankName = "";
	        NewAccountNumber = "";
	        Message = "Added. Click Save to persist.";
	        BanksChanged?.Invoke();
	    }

	    private void ResequenceDisplayIds()
	    {
	        for (var i = 0; i < Banks.Count; i++)
	        {
	            Banks[i].DisplayId = i + 1;
	        }
	    }

	    private void SaveSelected()
	    {
        if (IsLocked) return;
        if (SelectedBank is null) return;
	        ConfirmDialogService.ConfirmSave(() =>
	        {
            if (SelectedBank.Id == 0)
            {
                _db.InsertBank(DepartmentId, SelectedBank.Name, SelectedBank.AccountNumber);
            }
            else
            {
                _db.UpdateBank(SelectedBank.Id, DepartmentId, SelectedBank.Name, SelectedBank.AccountNumber, SelectedBank.Active);
            }
            Refresh();
            IsLocked = true;
	            Message = "Saved.";
	            BanksChanged?.Invoke();
	        });
	    }

	    private void SaveAll()
	    {
        if (IsLocked) return;
	        ConfirmDialogService.ConfirmSave(() =>
	        {
            foreach (var row in Banks)
            {
                if (row.Id == 0 && string.IsNullOrWhiteSpace(row.Name)) continue;

                if (row.Id == 0)
                {
                    _db.InsertBank(DepartmentId, row.Name, row.AccountNumber);
                }
                else
                {
                    _db.UpdateBank(row.Id, DepartmentId, row.Name, row.AccountNumber, row.Active);
                }
            }

            Refresh();
            IsLocked = true;
	            Message = "Saved.";
	            BanksChanged?.Invoke();
	        });
	    }

	    private void DeleteSelected()
	    {
        if (SelectedBank is null) return;
        if (SelectedBank.Id == 0)
        {
            Banks.Remove(SelectedBank);
            SelectedBank = null;
            Message = "Removed.";
            return;
        }

	        _db.DeleteBank(SelectedBank.Id);
	        SelectedBank = null;
	        Refresh();
	        Message = "Deleted.";
	        BanksChanged?.Invoke();
	    }
}
