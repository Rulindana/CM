using System.Collections.ObjectModel;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class ExtraViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private long _departmentId;
    private string _newSourceName = "";
    private string _newAccountNumber = "";
    private SqliteAppDb.ExtraIncomeSourceRow? _selectedSource;
    private string _message = "";
    private bool _isLocked;
    private bool _canEdit;

    public ExtraViewModel(SqliteAppDb db)
    {
        _db = db;
        Sources = new ObservableCollection<SqliteAppDb.ExtraIncomeSourceRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        AddCommand = new SimpleCommand(Add, () => CanEdit && !IsLocked);
        AddRowCommand = new SimpleCommand(AddRow, () => CanEdit && !IsLocked);
        UnlockCommand = new SimpleCommand(Unlock, () => IsLocked && CanEdit);
        DeleteSelectedCommand = new ParamCommand(DeleteSelected, _ => CanEdit && !IsLocked);
        SaveSelectedCommand = new ParamCommand(SaveSelected, _ => CanEdit && !IsLocked);
        SaveAllCommand = new SimpleCommand(SaveAll, () => CanEdit && !IsLocked);
        IsLocked = true;
        Refresh();
    }

    public event Action? SourcesChanged;

    public ObservableCollection<SqliteAppDb.ExtraIncomeSourceRow> Sources { get; }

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

    public bool CanEdit
    {
        get => _canEdit;
        set
        {
            if (_canEdit == value) return;
            _canEdit = value;
            RaisePropertyChanged();
            AddCommand.RaiseCanExecuteChanged();
            AddRowCommand.RaiseCanExecuteChanged();
            UnlockCommand.RaiseCanExecuteChanged();
            DeleteSelectedCommand.RaiseCanExecuteChanged();
            SaveSelectedCommand.RaiseCanExecuteChanged();
            SaveAllCommand.RaiseCanExecuteChanged();
            Refresh();
        }
    }

    public string NewSourceName
    {
        get => _newSourceName;
        set { _newSourceName = value; RaisePropertyChanged(); }
    }

    public string NewAccountNumber
    {
        get => _newAccountNumber;
        set { _newAccountNumber = value; RaisePropertyChanged(); }
    }

    public SqliteAppDb.ExtraIncomeSourceRow? SelectedSource
    {
        get => _selectedSource;
        set
        {
            _selectedSource = value;
            RaisePropertyChanged();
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
    public ParamCommand DeleteSelectedCommand { get; }
    public ParamCommand SaveSelectedCommand { get; }
    public SimpleCommand SaveAllCommand { get; }

    public bool IsLocked
    {
        get => _isLocked;
        private set
        {
            if (_isLocked == value) return;
            _isLocked = value;
            RaisePropertyChanged();
            AddCommand.RaiseCanExecuteChanged();
            AddRowCommand.RaiseCanExecuteChanged();
            UnlockCommand.RaiseCanExecuteChanged();
            SaveAllCommand.RaiseCanExecuteChanged();
        }
    }

    private void Refresh()
    {
        Sources.Clear();
        if (DepartmentId != 0)
        {
            var display = 1;
            foreach (var source in _db.ListExtraIncomeSources(DepartmentId))
            {
                source.DisplayId = display++;
                Sources.Add(source);
            }
        }

        var hasSavedRows = Sources.Any(x => x.Id != 0);
        Sources.Add(new SqliteAppDb.ExtraIncomeSourceRow
        {
            DisplayId = Sources.Count + 1,
            Id = 0,
            DepartmentId = DepartmentId,
            Name = "",
            AccountNumber = "",
            Active = true,
        });

        IsLocked = !CanEdit || hasSavedRows;
        Message = "";
        SourcesChanged?.Invoke();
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
        var row = new SqliteAppDb.ExtraIncomeSourceRow
        {
            DisplayId = Sources.Count + 1,
            Id = 0,
            DepartmentId = DepartmentId,
            Name = "",
            AccountNumber = "",
            Active = true,
        };
        Sources.Add(row);
        SelectedSource = row;
        Message = "";
    }

    private void Add()
    {
        if (IsLocked || DepartmentId == 0) return;
        var name = (NewSourceName ?? "").Trim();
        if (name.Length == 0)
        {
            Message = "";
            return;
        }

        var staged = new SqliteAppDb.ExtraIncomeSourceRow
        {
            Id = 0,
            DepartmentId = DepartmentId,
            Name = name,
            AccountNumber = NewAccountNumber,
            Active = true,
        };

        var insertIndex = Math.Max(0, Sources.Count - 1);
        Sources.Insert(insertIndex, staged);
        ResequenceDisplayIds();
        SelectedSource = staged;

        NewSourceName = "";
        NewAccountNumber = "";
        Message = "Added. Click Save to persist.";
        SourcesChanged?.Invoke();
    }

    private void ResequenceDisplayIds()
    {
        for (var i = 0; i < Sources.Count; i++)
        {
            Sources[i].DisplayId = i + 1;
        }
    }

    private void SaveSelected(object? parameter)
    {
        if (IsLocked) return;
        var selected = parameter as SqliteAppDb.ExtraIncomeSourceRow ?? SelectedSource;
        if (selected is null) return;
        ConfirmDialogService.ConfirmSave(() =>
        {
            if (selected.Id == 0)
            {
                _db.InsertExtraIncomeSource(DepartmentId, selected.Name, selected.AccountNumber);
            }
            else
            {
                _db.UpdateExtraIncomeSource(selected.Id, DepartmentId, selected.Name, selected.AccountNumber, selected.Active);
            }
            Refresh();
            IsLocked = true;
            Message = "Saved.";
            SourcesChanged?.Invoke();
        });
    }

    private void SaveAll()
    {
        if (IsLocked) return;
        ConfirmDialogService.ConfirmSave(() =>
        {
            foreach (var row in Sources)
            {
                if (row.Id == 0 && string.IsNullOrWhiteSpace(row.Name)) continue;

                if (row.Id == 0)
                {
                    _db.InsertExtraIncomeSource(DepartmentId, row.Name, row.AccountNumber);
                }
                else
                {
                    _db.UpdateExtraIncomeSource(row.Id, DepartmentId, row.Name, row.AccountNumber, row.Active);
                }
            }

            Refresh();
            IsLocked = true;
            Message = "Saved.";
            SourcesChanged?.Invoke();
        });
    }

    private void DeleteSelected(object? parameter)
    {
        var selected = parameter as SqliteAppDb.ExtraIncomeSourceRow ?? SelectedSource;
        if (selected is null) return;
        if (selected.Id == 0)
        {
            Sources.Remove(selected);
            SelectedSource = null;
            Message = "Removed.";
            SourcesChanged?.Invoke();
            return;
        }

        _db.DeleteExtraIncomeSource(selected.Id);
        SelectedSource = null;
        Refresh();
        Message = "Deleted.";
        SourcesChanged?.Invoke();
    }
}
