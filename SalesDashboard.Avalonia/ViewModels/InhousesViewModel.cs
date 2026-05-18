using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class InhouseRow : NotifyBase
{
    private long _id;
    private DateTimeOffset _date;
    private string _name = "";
    private string _amount = "";

    public long Id
    {
        get => _id;
        set { _id = value; RaisePropertyChanged(); }
    }

    public DateTimeOffset Date
    {
        get => _date;
        set { _date = value; RaisePropertyChanged(); }
    }

    public string Name
    {
        get => _name;
        set { _name = value; RaisePropertyChanged(); }
    }

    public string Amount
    {
        get => _amount;
        set { _amount = value; RaisePropertyChanged(); }
    }
}

public sealed class InhousesViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DateTimeOffset _month = DateTimeOffset.Now;
    private bool _canEdit;

    public InhousesViewModel(SqliteAppDb db)
    {
        _db = db;
        CafeRows = new ObservableCollection<InhouseRow>();
        BakeryRows = new ObservableCollection<InhouseRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SetThisMonthCommand = new SimpleCommand(SetThisMonth);
        AddCafeRowCommand = new SimpleCommand(() => CafeRows.Add(NewRow()), () => CanEdit);
        AddBakeryRowCommand = new SimpleCommand(() => BakeryRows.Add(NewRow()), () => CanEdit);
        SaveCommand = new SimpleCommand(SaveAll, () => CanEdit);
        DeleteSelectedCommand = new SimpleCommand(DeleteSelected, () => CanEdit);
        Refresh();
    }

    public bool CanEdit
    {
        get => _canEdit;
        set
        {
            _canEdit = value;
            RaisePropertyChanged();
            AddCafeRowCommand.RaiseCanExecuteChanged();
            AddBakeryRowCommand.RaiseCanExecuteChanged();
            SaveCommand.RaiseCanExecuteChanged();
            DeleteSelectedCommand.RaiseCanExecuteChanged();
        }
    }

    public DateTimeOffset Month
    {
        get => _month;
        set { _month = value; RaisePropertyChanged(); RaisePropertyChanged(nameof(CafeTotal)); RaisePropertyChanged(nameof(BakeryTotal)); }
    }

    public ObservableCollection<InhouseRow> CafeRows { get; }
    public ObservableCollection<InhouseRow> BakeryRows { get; }

    public InhouseRow? SelectedCafeRow { get; set; }
    public InhouseRow? SelectedBakeryRow { get; set; }

    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SetThisMonthCommand { get; }
    public SimpleCommand AddCafeRowCommand { get; }
    public SimpleCommand AddBakeryRowCommand { get; }
    public SimpleCommand SaveCommand { get; }
    public SimpleCommand DeleteSelectedCommand { get; }

    public decimal CafeTotal => CafeRows.Sum(r => ParseMoney(r.Amount));
    public decimal BakeryTotal => BakeryRows.Sum(r => ParseMoney(r.Amount));

    private static InhouseRow NewRow() => new() { Date = DateTimeOffset.Now };

    private void SetThisMonth()
    {
        Month = DateTimeOffset.Now;
        Refresh();
    }

    public void Refresh()
    {
        var monthDate = DateOnly.FromDateTime(Month.DateTime);
        var start = new DateOnly(monthDate.Year, monthDate.Month, 1);
        var end = start.AddMonths(1).AddDays(-1);

        Load(Department.Cafe, CafeRows, start, end);
        Load(Department.Bakery, BakeryRows, start, end);
        RaisePropertyChanged(nameof(CafeTotal));
        RaisePropertyChanged(nameof(BakeryTotal));
    }

    private void Load(Department department, ObservableCollection<InhouseRow> target, DateOnly start, DateOnly end)
    {
        target.Clear();
        foreach (var e in _db.ListInhouseEntries(department, start, end))
        {
            target.Add(new InhouseRow
            {
                Id = e.Id,
                Date = new DateTimeOffset(e.Date.ToDateTime(TimeOnly.MinValue)),
                Name = e.Name,
                Amount = e.Amount.ToString("0"),
            });
        }
    }

    private void SaveAll()
    {
        Save(Department.Cafe, CafeRows);
        Save(Department.Bakery, BakeryRows);
        Refresh();
    }

    private void Save(Department department, IEnumerable<InhouseRow> rows)
    {
        foreach (var r in rows)
        {
            var date = DateOnly.FromDateTime(r.Date.DateTime);
            var name = (r.Name ?? "").Trim();
            var amount = ParseMoney(r.Amount);

            if (string.IsNullOrWhiteSpace(name) && amount == 0m)
            {
                // ignore empty draft rows
                continue;
            }

            if (r.Id == 0)
            {
                var id = _db.InsertInhouseEntry(new InhouseEntry
                {
                    Department = department,
                    Date = date,
                    Name = name,
                    Amount = amount,
                });
                r.Id = id;
            }
            else
            {
                _db.UpdateInhouseEntry(new InhouseEntry
                {
                    Id = r.Id,
                    Department = department,
                    Date = date,
                    Name = name,
                    Amount = amount,
                });
            }
        }
    }

    private void DeleteSelected()
    {
        if (SelectedCafeRow is { Id: > 0 } cafe)
        {
            _db.DeleteInhouseEntry(cafe.Id);
        }
        if (SelectedBakeryRow is { Id: > 0 } bakery)
        {
            _db.DeleteInhouseEntry(bakery.Id);
        }
        Refresh();
    }

    private static decimal ParseMoney(string raw)
    {
        var trimmed = (raw ?? "").Trim().Replace(",", "");
        return decimal.TryParse(trimmed, out var value) ? value : 0m;
    }
}

