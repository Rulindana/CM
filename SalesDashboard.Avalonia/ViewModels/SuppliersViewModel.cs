using System.Collections.ObjectModel;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class SuppliersViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private string _newSupplierName = "";
    private string _newSupplierPhone = "";
    private string _newSupplierNid = "";
    private SqliteAppDb.SupplierRow? _selectedSupplier;
    private string _message = "";

    public SuppliersViewModel(SqliteAppDb db)
    {
        _db = db;
        Suppliers = new ObservableCollection<SqliteAppDb.SupplierRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        AddCommand = new SimpleCommand(Add);
        AddRowCommand = new SimpleCommand(AddRow);
        DeleteSelectedCommand = new SimpleCommand(DeleteSelected, () => SelectedSupplier is not null);
        SaveSelectedCommand = new SimpleCommand(SaveSelected, () => SelectedSupplier is not null);
        Refresh();
    }

    public ObservableCollection<SqliteAppDb.SupplierRow> Suppliers { get; }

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
    public SimpleCommand DeleteSelectedCommand { get; }
    public SimpleCommand SaveSelectedCommand { get; }

    private void Refresh()
    {
        Suppliers.Clear();
        foreach (var s in _db.ListSuppliers())
        {
            Suppliers.Add(s);
        }
        // Always keep a blank row at the bottom (Excel-like entry).
        Suppliers.Add(new SqliteAppDb.SupplierRow
        {
            Id = 0,
            Name = "",
            Phone = "",
            Nid = "",
            Active = true,
        });
        Message = "";
    }

    private void AddRow()
    {
        var row = new SqliteAppDb.SupplierRow
        {
            Id = 0,
            Name = "",
            Phone = "",
            Nid = "",
            Active = true,
        };
        Suppliers.Add(row);
        SelectedSupplier = row;
        Message = "Edit the row, then click Save.";
    }

    private void Add()
    {
        var name = (NewSupplierName ?? "").Trim();
        if (name.Length == 0)
        {
            Message = "Enter a supplier name.";
            return;
        }

        _db.InsertSupplier(name, NewSupplierPhone, NewSupplierNid);
        NewSupplierName = "";
        NewSupplierPhone = "";
        NewSupplierNid = "";
        Refresh();
        Message = "Saved.";
    }

    private void SaveSelected()
    {
        if (SelectedSupplier is null) return;
        if (SelectedSupplier.Id == 0)
        {
            _db.InsertSupplier(SelectedSupplier.Name, SelectedSupplier.Phone, SelectedSupplier.Nid);
        }
        else
        {
            _db.UpdateSupplier(
                SelectedSupplier.Id,
                SelectedSupplier.Name,
                SelectedSupplier.Phone,
                SelectedSupplier.Nid,
                SelectedSupplier.Active);
        }
        Refresh();
        Message = "Saved.";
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
