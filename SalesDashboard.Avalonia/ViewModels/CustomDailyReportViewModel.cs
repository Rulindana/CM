using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class CustomDailyReportViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DepartmentConfigRow? _department;
    private DateTimeOffset _date = DateTimeOffset.Now;

    public CustomDailyReportViewModel(SqliteAppDb db)
    {
        _db = db;
        Rows = new ObservableCollection<CustomTableRow>();
        RefreshCommand = new SimpleCommand(Refresh);
    }

    public DepartmentConfigRow? Department
    {
        get => _department;
        set { _department = value; RaisePropertyChanged(); Refresh(); }
    }

    public DateTimeOffset Date
    {
        get => _date;
        set { _date = value; RaisePropertyChanged(); Refresh(); }
    }

    public ObservableCollection<CustomTableRow> Rows { get; }
    public SimpleCommand RefreshCommand { get; }

    public void Refresh()
    {
        Rows.Clear();
        if (Department is null) return;

        var d = DateOnly.FromDateTime(Date.DateTime);
        var entries = _db.ListDepartmentShiftEntries(Department.Id, d);
        if (entries.Count == 0) return;

        var meaning = entries.Select(x => x.Meaning).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "";
        Rows.Add(new CustomTableRow
        {
            Date = d.ToString("dd-MMM"),
            Sales = entries.Sum(x => x.Sales),
            Payouts = entries.Sum(x => x.Payouts),
            Over = entries.Sum(x => x.Over),
            Short = entries.Sum(x => x.Short),
            Deposits = entries.Sum(x => x.Deposits),
            Visa = entries.Sum(x => x.Visa),
            ImBank = entries.Sum(x => x.ImBank ?? 0m),
            BprBank = entries.Sum(x => x.Bpr ?? 0m),
            Equity = entries.Sum(x => x.Equity ?? 0m),
            Coffee = entries.Sum(x => x.Coffee),
            Expenses = entries.Sum(x => x.Expenses),
            ExtraIncome = entries.Sum(x => x.ExtraIncome),
            Stuff = entries.Sum(x => x.Stuff),
            Inhouse = entries.Sum(x => x.Inhouse),
            Meaning = meaning,
        });
    }
}

