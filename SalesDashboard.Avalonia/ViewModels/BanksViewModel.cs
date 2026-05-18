using System.Collections.ObjectModel;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class BanksViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private string _newBankName = "";
    private string _newAccountNumber = "";
    private SqliteAppDb.BankRow? _selectedBank;
    private string _message = "";

    public BanksViewModel(SqliteAppDb db)
    {
        _db = db;
        Banks = new ObservableCollection<SqliteAppDb.BankRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        AddCommand = new SimpleCommand(Add);
        AddRowCommand = new SimpleCommand(AddRow);
        DeleteSelectedCommand = new SimpleCommand(DeleteSelected, () => SelectedBank is not null);
        SaveSelectedCommand = new SimpleCommand(SaveSelected, () => SelectedBank is not null);
        Refresh();
    }

    public ObservableCollection<SqliteAppDb.BankRow> Banks { get; }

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
    public SimpleCommand DeleteSelectedCommand { get; }
    public SimpleCommand SaveSelectedCommand { get; }

    private void Refresh()
    {
        Banks.Clear();
        foreach (var b in _db.ListBanks())
        {
            Banks.Add(b);
        }
        // Always keep a blank row at the bottom (Excel-like entry).
        Banks.Add(new SqliteAppDb.BankRow
        {
            Id = 0,
            Name = "",
            AccountNumber = "",
            Active = true,
        });
        Message = "";
    }

    private void AddRow()
    {
        var row = new SqliteAppDb.BankRow
        {
            Id = 0,
            Name = "",
            AccountNumber = "",
            Active = true,
        };
        Banks.Add(row);
        SelectedBank = row;
        Message = "Edit the row, then click Save.";
    }

    private void Add()
    {
        var name = (NewBankName ?? "").Trim();
        if (name.Length == 0)
        {
            Message = "Enter a bank name.";
            return;
        }

        _db.InsertBank(name, NewAccountNumber);
        NewBankName = "";
        NewAccountNumber = "";
        Refresh();
        Message = "Saved.";
    }

    private void SaveSelected()
    {
        if (SelectedBank is null) return;
        if (SelectedBank.Id == 0)
        {
            _db.InsertBank(SelectedBank.Name, SelectedBank.AccountNumber);
        }
        else
        {
            _db.UpdateBank(SelectedBank.Id, SelectedBank.Name, SelectedBank.AccountNumber, SelectedBank.Active);
        }
        Refresh();
        Message = "Saved.";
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
    }
}
