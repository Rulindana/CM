using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class ExtraCoffeeRow : NotifyBase
{
    private readonly SqliteAppDb _db;
    private decimal _deposited;
    private decimal _expenses;

    public ExtraCoffeeRow(SqliteAppDb db, DateOnly date)
    {
        _db = db;
        Date = date;
        SaveCommand = new SimpleCommand(Save);
    }

    public DateOnly Date { get; }
    public string DateLabel => Date.ToString("dd-MMM");

    public decimal BakeryEarned { get; init; }

    public decimal Deposited
    {
        get => _deposited;
        set { _deposited = value; RaisePropertyChanged(); }
    }

    public decimal Expenses
    {
        get => _expenses;
        set { _expenses = value; RaisePropertyChanged(); }
    }

    public SimpleCommand SaveCommand { get; }

    public void Load()
    {
        var a = _db.GetExtraAdjustment(Department.Bakery, Date, ExtraKind.CoffeeCup);
        _deposited = a.Deposited;
        _expenses = a.Expenses;
        RaisePropertyChanged(nameof(Deposited));
        RaisePropertyChanged(nameof(Expenses));
    }

    private void Save()
    {
        _db.UpsertExtraAdjustment(new ExtraAdjustment
        {
            Department = Department.Bakery,
            Date = Date,
            Kind = ExtraKind.CoffeeCup,
            Deposited = Deposited,
            Expenses = Expenses,
        });
    }
}

public sealed class ExtraDeliveryRow : NotifyBase
{
    private readonly SqliteAppDb _db;
    private decimal _cafeDeposited;
    private decimal _cafeExpenses;
    private decimal _bakeryDeposited;
    private decimal _bakeryExpenses;

    public ExtraDeliveryRow(SqliteAppDb db, DateOnly date)
    {
        _db = db;
        Date = date;
        SaveCommand = new SimpleCommand(Save);
    }

    public DateOnly Date { get; }
    public string DateLabel => Date.ToString("dd-MMM");

    public decimal CafeEarned { get; init; }
    public decimal BakeryEarned { get; init; }

    public decimal CafeDeposited
    {
        get => _cafeDeposited;
        set { _cafeDeposited = value; RaisePropertyChanged(); }
    }

    public decimal CafeExpenses
    {
        get => _cafeExpenses;
        set { _cafeExpenses = value; RaisePropertyChanged(); }
    }

    public decimal BakeryDeposited
    {
        get => _bakeryDeposited;
        set { _bakeryDeposited = value; RaisePropertyChanged(); }
    }

    public decimal BakeryExpenses
    {
        get => _bakeryExpenses;
        set { _bakeryExpenses = value; RaisePropertyChanged(); }
    }

    public SimpleCommand SaveCommand { get; }

    public void Load()
    {
        var cafe = _db.GetExtraAdjustment(Department.Cafe, Date, ExtraKind.Delivery);
        var bakery = _db.GetExtraAdjustment(Department.Bakery, Date, ExtraKind.Delivery);
        _cafeDeposited = cafe.Deposited;
        _cafeExpenses = cafe.Expenses;
        _bakeryDeposited = bakery.Deposited;
        _bakeryExpenses = bakery.Expenses;
        RaisePropertyChanged(nameof(CafeDeposited));
        RaisePropertyChanged(nameof(CafeExpenses));
        RaisePropertyChanged(nameof(BakeryDeposited));
        RaisePropertyChanged(nameof(BakeryExpenses));
    }

    private void Save()
    {
        _db.UpsertExtraAdjustment(new ExtraAdjustment
        {
            Department = Department.Cafe,
            Date = Date,
            Kind = ExtraKind.Delivery,
            Deposited = CafeDeposited,
            Expenses = CafeExpenses,
        });
        _db.UpsertExtraAdjustment(new ExtraAdjustment
        {
            Department = Department.Bakery,
            Date = Date,
            Kind = ExtraKind.Delivery,
            Deposited = BakeryDeposited,
            Expenses = BakeryExpenses,
        });
    }
}

public sealed class ExtraViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DateTimeOffset _month = DateTimeOffset.Now;
    private bool _canEdit;

    public ExtraViewModel(SqliteAppDb db)
    {
        _db = db;
        CoffeeRows = new ObservableCollection<ExtraCoffeeRow>();
        DeliveryRows = new ObservableCollection<ExtraDeliveryRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SetThisMonthCommand = new SimpleCommand(SetThisMonth);
        Refresh();
    }

    public bool CanEdit
    {
        get => _canEdit;
        set { _canEdit = value; RaisePropertyChanged(); }
    }

    public DateTimeOffset Month
    {
        get => _month;
        set { _month = value; RaisePropertyChanged(); }
    }

    public ObservableCollection<ExtraCoffeeRow> CoffeeRows { get; }
    public ObservableCollection<ExtraDeliveryRow> DeliveryRows { get; }

    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SetThisMonthCommand { get; }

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

        var bakeryEntries = _db.ListShiftEntries(Department.Bakery, start, end);
        var cafeEntries = _db.ListShiftEntries(Department.Cafe, start, end);

        CoffeeRows.Clear();
        DeliveryRows.Clear();

        for (var d = start; d <= end; d = d.AddDays(1))
        {
            var bakeryDay = bakeryEntries.Where(e => e.Date == d).ToList();
            var cafeDay = cafeEntries.Where(e => e.Date == d).ToList();

            var coffeeRow = new ExtraCoffeeRow(_db, d)
            {
                BakeryEarned = bakeryDay.Sum(x => x.Coffee),
            };
            coffeeRow.Load();
            CoffeeRows.Add(coffeeRow);

            var deliveryRow = new ExtraDeliveryRow(_db, d)
            {
                CafeEarned = cafeDay.Sum(x => x.Delivery),
                BakeryEarned = bakeryDay.Sum(x => x.Delivery),
            };
            deliveryRow.Load();
            DeliveryRows.Add(deliveryRow);
        }
    }
}

