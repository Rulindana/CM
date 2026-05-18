using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed record CustomYearRow
{
    public string Month { get; init; } = "";
    public decimal Sales { get; init; }
    public decimal Payouts { get; init; }
    public decimal Gross => Sales - Payouts;
    public decimal Deposits { get; init; }
    public decimal Short { get; init; }
    public decimal Over { get; init; }
    public decimal Visa { get; init; }
    public decimal Coffee { get; init; }
    public decimal Expenses { get; init; }
    public decimal ExtraIncome { get; init; }
}

public sealed class CustomYearTableViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DepartmentConfigRow? _department;
    private DateTimeOffset _year = DateTimeOffset.Now;

    public CustomYearTableViewModel(SqliteAppDb db)
    {
        _db = db;
        Rows = new ObservableCollection<CustomYearRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SetThisYearCommand = new SimpleCommand(SetThisYear);
    }

    public DepartmentConfigRow? Department
    {
        get => _department;
        set { _department = value; RaisePropertyChanged(); Refresh(); }
    }

    public DateTimeOffset Year
    {
        get => _year;
        set { _year = value; RaisePropertyChanged(); Refresh(); }
    }

    public ObservableCollection<CustomYearRow> Rows { get; }
    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SetThisYearCommand { get; }

    private void SetThisYear()
    {
        Year = DateTimeOffset.Now;
        Refresh();
    }

    public void Refresh()
    {
        Rows.Clear();
        if (Department is null) return;

        var year = Year.Year;
        for (var m = 1; m <= 12; m++)
        {
            var start = new DateOnly(year, m, 1);
            var end = start.AddMonths(1).AddDays(-1);
            var entries = _db.ListDepartmentShiftEntries(Department.Id, start, end);
            Rows.Add(new CustomYearRow
            {
                Month = start.ToString("MMM"),
                Sales = entries.Sum(x => x.Sales),
                Payouts = entries.Sum(x => x.Payouts),
                Deposits = entries.Sum(x => x.Deposits),
                Over = entries.Sum(x => x.Over),
                Short = entries.Sum(x => x.Short),
                Visa = entries.Sum(x => x.Visa),
                Coffee = entries.Sum(x => x.Coffee),
                Expenses = entries.Sum(x => x.Expenses),
                ExtraIncome = entries.Sum(x => x.ExtraIncome),
            });
        }
    }
}
