using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;
using System;
using System.Linq;

namespace SalesDashboard.Avalonia;

public sealed class CustomPeriodTableViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private DepartmentConfigRow? _department;
    private DateTimeOffset _anchor = DateTimeOffset.Now;

    public CustomPeriodTableViewModel(SqliteAppDb db)
    {
        _db = db;
        Rows = new ObservableCollection<CustomTableRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SetThisWeekCommand = new SimpleCommand(SetThisWeek);
        SetThisMonthCommand = new SimpleCommand(SetThisMonth);
        ExportPdfCommand = new SimpleCommand(ExportPdf, () => Rows.Count > 0);
    }

    public DepartmentConfigRow? Department
    {
        get => _department;
        set { _department = value; RaisePropertyChanged(); Refresh(); }
    }

    public DateTimeOffset Anchor
    {
        get => _anchor;
        set { _anchor = value; RaisePropertyChanged(); Refresh(); }
    }

    public ObservableCollection<CustomTableRow> Rows { get; }
    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SetThisWeekCommand { get; }
    public SimpleCommand SetThisMonthCommand { get; }
    public SimpleCommand ExportPdfCommand { get; }

    private string _exportMessage = "";
    public string ExportMessage
    {
        get => _exportMessage;
        private set { _exportMessage = value; RaisePropertyChanged(); }
    }

    public string RangeLabel
    {
        get
        {
            var (s, e) = GetRange();
            return $"{s:yyyy-MM-dd} → {e:yyyy-MM-dd}";
        }
    }

    public bool UseWeekRange { get; set; } = true;

    private void SetThisWeek()
    {
        UseWeekRange = true;
        Anchor = DateTimeOffset.Now;
        Refresh();
    }

    private void SetThisMonth()
    {
        UseWeekRange = false;
        Anchor = DateTimeOffset.Now;
        Refresh();
    }

    private (DateOnly start, DateOnly end) GetRange()
    {
        var d = DateOnly.FromDateTime(Anchor.DateTime);
        if (UseWeekRange)
        {
            var diff = ((int)d.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            var start = d.AddDays(-diff);
            return (start, start.AddDays(6));
        }
        var startM = new DateOnly(d.Year, d.Month, 1);
        return (startM, startM.AddMonths(1).AddDays(-1));
    }

    public void Refresh()
    {
        Rows.Clear();
        RaisePropertyChanged(nameof(RangeLabel));
        if (Department is null) return;

        var (start, end) = GetRange();
        var entries = _db.ListDepartmentShiftEntries(Department.Id, start, end);
        var byDate = entries.GroupBy(e => e.Date).OrderBy(g => g.Key).ToList();
        foreach (var g in byDate)
        {
            var meaning = g.Select(x => x.Meaning).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "";
            Rows.Add(new CustomTableRow
            {
                Date = g.Key.ToString("dd-MMM"),
                Sales = g.Sum(x => x.Sales),
                Payouts = g.Sum(x => x.Payouts),
                Over = g.Sum(x => x.Over),
                Short = g.Sum(x => x.Short),
                Deposits = g.Sum(x => x.Deposits),
                Visa = g.Sum(x => x.Visa),
                ImBank = g.Sum(x => x.ImBank ?? 0m),
                BprBank = g.Sum(x => x.Bpr ?? 0m),
                Equity = g.Sum(x => x.Equity ?? 0m),
                Coffee = 0m,
                Expenses = g.Sum(x => x.Expenses),
                ExtraIncome = g.Sum(x => x.ExtraIncome),
                Stuff = g.Sum(x => x.Stuff),
                Inhouse = g.Sum(x => x.Inhouse),
                Meaning = meaning,
            });
        }

        ExportPdfCommand.RaiseCanExecuteChanged();
    }

    private void ExportPdf()
    {
        try
        {
            if (Department is null) return;
            UseWeekRange = true;
            var (start, end) = GetRange();
            var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
            var companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
            var output = WeeklyPdfExporter.GetDefaultWeeklyOutputPath(companyName, Department.Name, start, end);
            WeeklyPdfExporter.ExportCustom(output, companyName, companyLogoPath, Department.Name, start, end, Rows.ToList());
            ExportMessage = $"Saved PDF: {output}";
            ConfirmDialogService.ShowInfo("Export complete", output);
        }
        catch (Exception ex)
        {
            ExportMessage = "Export failed.";
            AppLog.Error("Custom weekly PDF export failed", ex);
        }
    }
}
