using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;
using System.Linq;

namespace SalesDashboard.Avalonia;

public sealed class CafeYearReportViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private DateTimeOffset _year = DateTimeOffset.Now;
    private string _lastExportPath = "";
    private int _selectedYear;

    public CafeYearReportViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
    {
        _db = db;
        _adjustments = adjustments;
        Rows = new ObservableCollection<BakeryWeekBlockRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SetThisYearCommand = new SimpleCommand(SetThisYear);
        ExportPdfCommand = new SimpleCommand(ExportPdf);
        var nowYear = DateTimeOffset.Now.Year;
        YearOptions = new ObservableCollection<int>(Enumerable.Range(nowYear - 5, 11));
        _selectedYear = _year.Year;
        Refresh();
    }

    public DateTimeOffset Year
    {
        get => _year;
        set { _year = value; RaisePropertyChanged(); }
    }

    public ObservableCollection<int> YearOptions { get; }

    public int SelectedYear
    {
        get => _selectedYear;
        set
        {
            if (_selectedYear == value) return;
            _selectedYear = value;
            RaisePropertyChanged();
            UpdateYearFromSelectionAndRefresh();
        }
    }

    public ObservableCollection<BakeryWeekBlockRow> Rows { get; }
    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SetThisYearCommand { get; }
    public SimpleCommand ExportPdfCommand { get; }

    public string LastExportPath
    {
        get => _lastExportPath;
        private set { _lastExportPath = value; RaisePropertyChanged(); }
    }

    // Set by MainWindowViewModel when switching departments (so exports go to the right folder name).
    public string ActiveDepartmentNameForExport { get; set; } = "Cafe";

    private void SetThisYear()
    {
        var now = DateTimeOffset.Now;
        _selectedYear = now.Year;
        RaisePropertyChanged(nameof(SelectedYear));
        Year = new DateTimeOffset(now.Year, 1, 1, 0, 0, 0, now.Offset);
        Refresh();
    }

    private void UpdateYearFromSelectionAndRefresh()
    {
        var next = new DateTimeOffset(SelectedYear, 1, 1, 0, 0, 0, Year.Offset);
        if (Year.Year == next.Year) return;
        Year = next;
        Refresh();
    }

    public void Refresh()
    {
        var year = Year.Year;
        var monthReports = new List<CafeMonthReport>();

        for (var month = 1; month <= 12; month++)
        {
            var start = new DateOnly(year, month, 1);
            var end = start.AddMonths(1).AddDays(-1);

            var entries = _db.ListShiftEntries(Department.Cafe, start, end);
            var dayAdjustments = _db.ListDayAdjustments(Department.Cafe, start, end);
            var daily = CafeReportCalculator.BuildDailyTotals(start, end, entries, dayAdjustments);

            var week1Start = start;
            var week2Start = start.AddDays(7);
            var week3Start = start.AddDays(14);
            var week4Start = start.AddDays(21);

            var (m1, e1) = _adjustments.GetCafeWeekAdjustments(week1Start);
            var (m2, e2) = _adjustments.GetCafeWeekAdjustments(week2Start);
            var (m3, e3) = _adjustments.GetCafeWeekAdjustments(week3Start);
            var (m4, e4) = _adjustments.GetCafeWeekAdjustments(week4Start);

            var weeks = new List<CafeWeekReport>
            {
                CafeReportCalculator.Week(week1Start, Min(end, week1Start.AddDays(6)), daily, m1, e1),
                CafeReportCalculator.Week(week2Start, Min(end, week2Start.AddDays(6)), daily, m2, e2),
                CafeReportCalculator.Week(week3Start, Min(end, week3Start.AddDays(6)), daily, m3, e3),
                CafeReportCalculator.Week(week4Start, end, daily, m4, e4),
            };

            var (rent, payroll, _, _) = _adjustments.GetCafeMonthAdjustments(year, month);
            monthReports.Add(CafeReportCalculator.Month(year, month, weeks, rent, payroll));
        }

        var yr = CafeReportCalculator.Year(year, monthReports);

        Rows.Clear();
        Rows.Add(new BakeryWeekBlockRow { Label = "TOTAL SALES", Value = yr.TotalSales });
        Rows.Add(new BakeryWeekBlockRow { Label = "TOTAL PAYOUTS/DAILY", Value = yr.TotalPayouts });
        Rows.Add(new BakeryWeekBlockRow { Label = "GROSS PROFITS", Value = yr.GrossProfits });
        Rows.Add(new BakeryWeekBlockRow { Label = "SHORTS", Value = yr.Shorts });
        Rows.Add(new BakeryWeekBlockRow { Label = "ADVANCE", Value = yr.MomoCharges });
        Rows.Add(new BakeryWeekBlockRow { Label = "MONEY DEPOSITED PHONE", Value = yr.MoneyDepositedPhone });
        Rows.Add(new BakeryWeekBlockRow { Label = "EXPENSES/WEEKLY", Value = yr.ExpensesWeekly });
        Rows.Add(new BakeryWeekBlockRow { Label = "SAVINGS", Value = yr.Savings });
        Rows.Add(new BakeryWeekBlockRow { Label = "RENT", Value = yr.Rent });
        Rows.Add(new BakeryWeekBlockRow { Label = "PAYROLL", Value = yr.Payroll });
        Rows.Add(new BakeryWeekBlockRow { Label = "NET PROFITS", Value = yr.NetProfits });
        Rows.Add(new BakeryWeekBlockRow { Label = "VUBA VUBA (NET)", Value = yr.VubaVubaNet });
        Rows.Add(new BakeryWeekBlockRow { Label = "VISA TOTAL", Value = yr.VisaTotal });
        Rows.Add(new BakeryWeekBlockRow { Label = "MISSING", Value = yr.Missing });

        if (SelectedYear != year)
        {
            _selectedYear = year;
            RaisePropertyChanged(nameof(SelectedYear));
        }
    }

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;

    private void ExportPdf()
    {
        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
        var companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
        var deptName = string.IsNullOrWhiteSpace(ActiveDepartmentNameForExport) ? "Cafe" : ActiveDepartmentNameForExport;
        var path = WeeklyPdfExporter.GetDefaultYearlyOutputPath(companyName, deptName, Year.Year);
        var title = $"{companyName} • {deptName} • {Year.Year}";
        WeeklyPdfExporter.ExportSummaryBlocks(path, companyLogoPath, title, Rows.ToList());
        LastExportPath = path;
        ConfirmDialogService.ShowInfo("Export complete", path);
    }
}
