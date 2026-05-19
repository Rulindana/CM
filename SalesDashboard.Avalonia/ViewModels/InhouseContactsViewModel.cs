using System.Collections.ObjectModel;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class InhouseContactsViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private long _departmentId;
    private string _newFullName = "";
    private string _newPhone = "";
    private SqliteAppDb.InhouseContactRow? _selected;
    private string _message = "";
    private bool _isLocked;

    public InhouseContactsViewModel(SqliteAppDb db)
    {
        _db = db;
        Rows = new ObservableCollection<SqliteAppDb.InhouseContactRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        AddCommand = new SimpleCommand(Add);
        AddRowCommand = new SimpleCommand(AddRow);
        UnlockCommand = new SimpleCommand(Unlock, () => IsLocked);
        DeleteSelectedCommand = new SimpleCommand(DeleteSelected, () => SelectedRow is not null);
        SaveSelectedCommand = new SimpleCommand(SaveSelected, () => SelectedRow is not null);
        SaveAllCommand = new SimpleCommand(SaveAll, () => !IsLocked);
        IsLocked = true;
        Refresh();
    }

    public ObservableCollection<SqliteAppDb.InhouseContactRow> Rows { get; }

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

    public string NewFullName
    {
        get => _newFullName;
        set { _newFullName = value; RaisePropertyChanged(); }
    }

    public string NewPhone
    {
        get => _newPhone;
        set { _newPhone = value; RaisePropertyChanged(); }
    }

    public SqliteAppDb.InhouseContactRow? SelectedRow
    {
        get => _selected;
        set
        {
            _selected = value;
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
        Rows.Clear();
        if (DepartmentId != 0)
        {
            var display = 1;
            foreach (var r in _db.ListInhouseContacts(DepartmentId))
            {
                r.DisplayId = display++;
                Rows.Add(r);
            }
        }

        var hasSavedRows = Rows.Any(x => x.Id != 0);
        Rows.Add(new SqliteAppDb.InhouseContactRow
        {
            DisplayId = Rows.Count + 1,
            Id = 0,
            DepartmentId = DepartmentId,
            FullName = "",
            Phone = "",
            Active = true,
        });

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
        var row = new SqliteAppDb.InhouseContactRow
        {
            DisplayId = Rows.Count + 1,
            Id = 0,
            DepartmentId = DepartmentId,
            FullName = "",
            Phone = "",
            Active = true,
        };
        Rows.Add(row);
        SelectedRow = row;
        Message = "";
    }

    private void Add()
    {
        if (IsLocked) return;
        if (DepartmentId == 0) return;
        var fullName = (NewFullName ?? "").Trim();
        if (fullName.Length == 0)
        {
            Message = "";
            return;
        }

        // Stage into the table; persist on Save/Save All.
        var staged = new SqliteAppDb.InhouseContactRow
        {
            Id = 0,
            DepartmentId = DepartmentId,
            FullName = fullName,
            Phone = NewPhone,
            Active = true,
        };

        var insertIndex = Math.Max(0, Rows.Count - 1);
        Rows.Insert(insertIndex, staged);
        ResequenceDisplayIds();
        SelectedRow = staged;

        NewFullName = "";
        NewPhone = "";

        Message = "Added. Click Save to persist.";
    }

    private void ResequenceDisplayIds()
    {
        for (var i = 0; i < Rows.Count; i++)
        {
            Rows[i].DisplayId = i + 1;
        }
    }

    private void SaveSelected()
    {
        if (IsLocked) return;
        if (SelectedRow is null) return;

        ConfirmDialogService.ConfirmSave(() =>
        {
            var fullName = (SelectedRow.FullName ?? "").Trim();
            if (fullName.Length == 0) return;

            if (SelectedRow.Id == 0)
            {
                _db.InsertInhouseContact(DepartmentId, fullName, SelectedRow.Phone);
            }
            else
            {
                _db.UpdateInhouseContact(SelectedRow.Id, DepartmentId, fullName, SelectedRow.Phone, SelectedRow.Active);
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

        var rowsToSave = Rows.Where(x => x.Id != 0 || !string.IsNullOrWhiteSpace(x.FullName)).ToList();
        if (rowsToSave.Count == 0)
        {
            Message = "Nothing to save.";
            return;
        }

        ConfirmDialogService.ConfirmSave(() =>
        {
            foreach (var row in rowsToSave)
            {
                var fullName = (row.FullName ?? "").Trim();
                if (fullName.Length == 0) continue;

                if (row.Id == 0)
                {
                    _db.InsertInhouseContact(DepartmentId, fullName, row.Phone);
                }
                else
                {
                    _db.UpdateInhouseContact(row.Id, DepartmentId, fullName, row.Phone, row.Active);
                }
            }

            Refresh();
            IsLocked = true;
            Message = "Saved.";
        });
    }

    private void DeleteSelected()
    {
        if (SelectedRow is null) return;
        if (SelectedRow.Id == 0)
        {
            Rows.Remove(SelectedRow);
            SelectedRow = null;
            Message = "Removed.";
            return;
        }

        _db.DeleteInhouseContact(SelectedRow.Id);
        SelectedRow = null;
        Refresh();
        Message = "Deleted.";
    }
}
