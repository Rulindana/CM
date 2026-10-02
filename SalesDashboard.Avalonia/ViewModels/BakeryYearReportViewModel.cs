using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;
using System.Linq;
using System.Globalization;

namespace SalesDashboard.Avalonia;

public sealed class BakeryYearReportViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private long _departmentId;
    private DateTimeOffset _year = DateTimeOffset.Now;
    private string _lastExportPath = "";
    private int _selectedYear;

    public BakeryYearReportViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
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
    public string ActiveDepartmentNameForExport { get; set; } = "Bakery";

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
        if (DepartmentId == 0)
        {
            Rows.Clear();
            return;
        }

        var year = Year.Year;
        var monthReports = new List<BakeryMonthReport>();

        for (var month = 1; month <= 12; month++)
        {
            var start = new DateOnly(year, month, 1);
            var end = start.AddMonths(1).AddDays(-1);

            var unified = _db.ListDepartmentShiftEntries(DepartmentId, start, end);
            var entries = unified.Select(MapToLegacyShiftEntry).ToList();
            var dayAdjustments = BuildLegacyDayAdjustments(unified);
            var daily = BakeryReportCalculator.BuildDailyTotals(start, end, entries, dayAdjustments);

            var week1Start = start;
            var week2Start = start.AddDays(7);
            var week3Start = start.AddDays(14);
            var week4Start = start.AddDays(21);

            var (m1, e1) = _adjustments.GetWeekAdjustments(DepartmentId, week1Start);
            var (m2, e2) = _adjustments.GetWeekAdjustments(DepartmentId, week2Start);
            var (m3, e3) = _adjustments.GetWeekAdjustments(DepartmentId, week3Start);
            var (m4, e4) = _adjustments.GetWeekAdjustments(DepartmentId, week4Start);

            var weeks = new List<BakeryWeekReport>
            {
                BakeryReportCalculator.Week(week1Start, Min(end, week1Start.AddDays(6)), daily, m1, e1),
                BakeryReportCalculator.Week(week2Start, Min(end, week2Start.AddDays(6)), daily, m2, e2),
                BakeryReportCalculator.Week(week3Start, Min(end, week3Start.AddDays(6)), daily, m3, e3),
                BakeryReportCalculator.Week(week4Start, end, daily, m4, e4),
            };

            var (rent, payroll, _, _) = _adjustments.GetMonthAdjustments(DepartmentId, year, month);
            monthReports.Add(BakeryReportCalculator.Month(year, month, weeks, rent, payroll));
        }

        var yr = BakeryReportCalculator.Year(year, monthReports);

        Rows.Clear();
        Rows.Add(new BakeryWeekBlockRow { Label = "TOTAL SALES", Value = yr.TotalSales });
        Rows.Add(new BakeryWeekBlockRow { Label = "AVG SALES/DAY", Value = yr.AvgSalesPerDay });
        Rows.Add(new BakeryWeekBlockRow { Label = "TOTAL PAYOUTS/DAILY", Value = yr.TotalPayouts });
        Rows.Add(new BakeryWeekBlockRow { Label = "AVG PAYOUTS/DAY", Value = yr.AvgPayoutsPerDay });
        Rows.Add(new BakeryWeekBlockRow { Label = "GROSS PROFITS", Value = yr.GrossProfits });
        Rows.Add(new BakeryWeekBlockRow { Label = "AVG GROSS/DAY", Value = yr.AvgGrossPerDay });
        Rows.Add(new BakeryWeekBlockRow { Label = "SHORTS", Value = yr.Shorts });
        Rows.Add(new BakeryWeekBlockRow { Label = "ADVANCE", Value = yr.MomoCharges });
        Rows.Add(new BakeryWeekBlockRow { Label = "MONEY DEPOSITED PHONE", Value = yr.MoneyDepositedPhone });
        Rows.Add(new BakeryWeekBlockRow { Label = "EXPENSES/WEEKLY", Value = yr.ExpensesWeekly });
        Rows.Add(new BakeryWeekBlockRow { Label = "SAVINGS", Value = yr.Savings });
        Rows.Add(new BakeryWeekBlockRow { Label = "RENT", Value = yr.Rent });
        Rows.Add(new BakeryWeekBlockRow { Label = "PAYROLL", Value = yr.Payroll });
        Rows.Add(new BakeryWeekBlockRow { Label = "NET PROFITS", Value = yr.NetProfits });
        Rows.Add(new BakeryWeekBlockRow { Label = "VISA TOTAL", Value = yr.VisaTotal });
        Rows.Add(new BakeryWeekBlockRow { Label = "MISSING", Value = yr.Missing });

        if (SelectedYear != year)
        {
            _selectedYear = year;
            RaisePropertyChanged(nameof(SelectedYear));
        }
    }

    private static DateOnly Min(DateOnly a, DateOnly b) => a < b ? a : b;

    private static ShiftEntry MapToLegacyShiftEntry(DepartmentShiftEntry e) =>
        new()
        {
            Department = Department.Bakery,
            Date = e.Date,
            Shift = e.ShiftIndex == 0 ? ShiftType.AM : ShiftType.PM,
            Sales = e.Sales,
            Payouts = e.Payouts,
            Opening = e.Opening,
            Over = e.Over,
            Short = e.Short,
            Deposits = e.Deposits,
            Coffee = 0m,
            Delivery = e.Delivery,
            Visa = e.Visa,
            VisaEquity = e.VisaEquity,
            VisaBpr = e.VisaBpr,
            Equity = e.Equity,
            Bpr = e.Bpr,
            ImBank = e.ImBank,
            VubaVubaNetReceived = e.VubaVubaNetReceived,
            AmafiInkoko = e.AmafiInkoko,
            Expenses = e.Expenses,
            ExtraIncome = e.ExtraIncome,
            Stuff = e.Stuff,
            Inhouse = e.Inhouse,
            Meaning = 0m,
        };

    private static IReadOnlyList<DayAdjustment> BuildLegacyDayAdjustments(IEnumerable<DepartmentShiftEntry> entries)
    {
        return entries
            .GroupBy(e => e.Date)
            .Select(g =>
            {
                var first = g.OrderBy(x => x.ShiftIndex).First();
                return new DayAdjustment
                {
                    Department = Department.Bakery,
                    Date = first.Date,
                    Expenses = first.Expenses,
                    ExtraIncome = first.ExtraIncome,
                    Stuff = first.Stuff,
                    Inhouse = first.Inhouse,
                    Meaning = first.Meaning,
                };
            })
            .ToList();
    }

    private void ExportPdf()
    {
        var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
        var companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
        var deptName = string.IsNullOrWhiteSpace(ActiveDepartmentNameForExport) ? "Bakery" : ActiveDepartmentNameForExport;
        var title = $"{companyName} • {deptName} • {Year.Year}";
        var path = WeeklyPdfExporter.GetDefaultYearlyOutputPath(companyName, deptName, Year.Year);
        WeeklyPdfExporter.ExportSummaryBlocks(path, companyLogoPath, title, Rows.ToList());
        LastExportPath = path;
        ConfirmDialogService.ShowInfo("Export complete", path);
    }
}
