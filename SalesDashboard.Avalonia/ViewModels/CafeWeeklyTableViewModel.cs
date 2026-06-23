using System.Collections.ObjectModel;
using System.Globalization;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class CafeWeeklyTableViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private long _departmentId;
    private DateTimeOffset _weekStart = DateTimeOffset.Now;
    private DateTimeOffset _weekEnd = DateTimeOffset.Now;
    private CafeMonthlyRow? _totalRow;
    private WeeklySummaryViewModel? _summary;
    private bool _isSummaryVisible;
    private string _momoChargesText = "0";
    private bool _isMomoLocked;
    private string _summaryMessage = "";
    private string _exportMessage = "";
    private CafeWeekSnapshot? _snapshot;

    public CafeWeeklyTableViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
    {
        _db = db;
        _adjustments = adjustments;
        // Load the Cafe department ID directly — this view is always for the Cafe department.
        _departmentId = db.ListDepartments()
            .FirstOrDefault(d => d.Name.Contains("Cafe", StringComparison.OrdinalIgnoreCase))?.Id ?? 0;
        Rows = new ObservableCollection<CafeMonthlyRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SaveAllAdjustmentsCommand = new SimpleCommand(SaveAllAdjustments, () => Rows.Count > 0);
        SetThisWeekCommand = new SimpleCommand(SetThisWeek);
        ShowSummaryCommand = new SimpleCommand(() =>
        {
            EnsureSnapshot();
            Summary = BuildSummary(loadMomoChargesText: true);
            IsSummaryVisible = true;
        }, () => true);
        HideSummaryCommand = new SimpleCommand(() => IsSummaryVisible = false);
        SaveMomoChargesCommand = new SimpleCommand(SaveMomoCharges, () => Summary is not null);
        UnlockMomoChargesCommand = new SimpleCommand(UnlockMomoCharges, () => IsMomoLocked);
        ExportPdfCommand = new SimpleCommand(ExportPdf, () => Rows.Count > 0);
        SetThisWeek();
    }

    public long DepartmentId
    {
        get => _departmentId;
        set { _departmentId = value; Refresh(); }
    }

    public DateTimeOffset WeekStart    {
        get => _weekStart;
        set
        {
            var start = SnapToMonday(value);
            if (_weekStart.Date == start.Date) return;
            _weekStart = start;
            _weekEnd = start.AddDays(6);
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(WeekEnd));
            Refresh();
        }
    }

    public DateTimeOffset WeekEnd
    {
        get => _weekEnd;
        set
        {
            var end = SnapToSunday(value);
            if (_weekEnd.Date == end.Date) return;
            _weekEnd = end;
            _weekStart = end.AddDays(-6);
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(WeekStart));
            Refresh();
        }
    }

    public ObservableCollection<CafeMonthlyRow> Rows { get; }

    public CafeMonthlyRow? TotalRow
    {
        get => _totalRow;
        private set
        {
            if (ReferenceEquals(_totalRow, value)) return;
            _totalRow = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(HasTotalRow));
            RaisePropertyChanged(nameof(ShowTotalRow));
        }
    }

    public bool HasTotalRow => TotalRow is not null;
    public bool ShowTotalRow => IsTableVisible && HasTotalRow;

    public bool IsMomoLocked
    {
        get => _isMomoLocked;
        private set
        {
            if (_isMomoLocked == value) return;
            _isMomoLocked = value;
            RaisePropertyChanged();
            UnlockMomoChargesCommand.RaiseCanExecuteChanged();
            SaveMomoChargesCommand.RaiseCanExecuteChanged();
        }
    }

    public WeeklySummaryViewModel? Summary
    {
        get => _summary;
        private set
        {
            _summary = value;
            RaisePropertyChanged();
            ShowSummaryCommand.RaiseCanExecuteChanged();
            SaveMomoChargesCommand.RaiseCanExecuteChanged();
        }
    }

    public SimpleCommand UnlockMomoChargesCommand { get; }

    public bool IsSummaryVisible
    {
        get => _isSummaryVisible;
        set
        {
            if (_isSummaryVisible == value) return;
            _isSummaryVisible = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(IsTableVisible));
            RaisePropertyChanged(nameof(ShowTotalRow));
            RaisePropertyChanged(nameof(ShowSummaryButton));
        }
    }

    public bool IsTableVisible => !IsSummaryVisible;
    public bool ShowSummaryButton => !IsSummaryVisible;
    public SimpleCommand RefreshCommand { get; }
    public SimpleCommand SaveAllAdjustmentsCommand { get; }
    public SimpleCommand SetThisWeekCommand { get; }
    public SimpleCommand ShowSummaryCommand { get; }
    public SimpleCommand HideSummaryCommand { get; }
    public SimpleCommand SaveMomoChargesCommand { get; }
    public SimpleCommand ExportPdfCommand { get; }

    public string MomoChargesText
    {
        get => _momoChargesText;
        set
        {
            if (_momoChargesText == value) return;
            _momoChargesText = value;
            RaisePropertyChanged();
        }
    }

    public string SummaryMessage
    {
        get => _summaryMessage;
        private set { _summaryMessage = value; RaisePropertyChanged(); }
    }

    public string ExportMessage
    {
        get => _exportMessage;
        private set { _exportMessage = value; RaisePropertyChanged(); }
    }

    public string RangeLabel
    {
        get
        {
            var (start, end) = GetWeekRange();
            return $"{start:ddd, dd MMM yyyy} → {end:ddd, dd MMM yyyy}";
        }
    }

    private void SetThisWeek()
    {
        var start = SnapToMonday(DateTimeOffset.Now);
        _weekStart = start;
        _weekEnd = start.AddDays(6);
        RaisePropertyChanged(nameof(WeekStart));
        RaisePropertyChanged(nameof(WeekEnd));
        Refresh();
    }

    private (DateOnly start, DateOnly end) GetWeekRange()
    {
        var start = DateOnly.FromDateTime(WeekStart.DateTime);
        var end = DateOnly.FromDateTime(WeekEnd.DateTime);
        if (end < start) (start, end) = (end, start);
        if (end.DayNumber - start.DayNumber != 6) end = start.AddDays(6);
        return (start, end);
    }

    private static DateTimeOffset SnapToMonday(DateTimeOffset date)
    {
        var d = DateOnly.FromDateTime(date.DateTime);
        var diff = ((int)d.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var start = d.AddDays(-diff);
        return new DateTimeOffset(start.ToDateTime(TimeOnly.MinValue), date.Offset);
    }

    private static DateTimeOffset SnapToSunday(DateTimeOffset date)
    {
        var d = DateOnly.FromDateTime(date.DateTime);
        var diff = ((int)DayOfWeek.Sunday - (int)d.DayOfWeek + 7) % 7;
        var end = d.AddDays(diff);
        return new DateTimeOffset(end.ToDateTime(TimeOnly.MinValue), date.Offset);
    }

    public void Refresh()
    {
        var (start, end) = GetWeekRange();
        RaisePropertyChanged(nameof(RangeLabel));

        _snapshot = LoadSnapshot(start, end);

        Rows.Clear();
        foreach (var row in _snapshot.DayRows)
        {
            Rows.Add(row);
        }

        TotalRow = _snapshot.TotalRow;
        SummaryMessage = "";
        SaveAllAdjustmentsCommand.RaiseCanExecuteChanged();
        ExportPdfCommand.RaiseCanExecuteChanged();

        Summary = BuildSummary(loadMomoChargesText: true);
        if (IsSummaryVisible)
        {
            Summary = BuildSummary(loadMomoChargesText: false);
        }
    }

    private CafeWeekSnapshot EnsureSnapshot()
    {
        var (start, end) = GetWeekRange();
        if (_snapshot is not null && _snapshot.Start == start && _snapshot.End == end)
        {
            return _snapshot;
        }

        _snapshot = LoadSnapshot(start, end);
        return _snapshot;
    }

    private CafeWeekSnapshot LoadSnapshot(DateOnly start, DateOnly end)
    {
        var entries = _db.ListShiftEntries(Department.Cafe, start, end).ToList();
        var adjustments = _db.ListDayAdjustments(Department.Cafe, start, end).ToList();
        var daily = CafeReportCalculator.BuildDailyTotals(start, end, entries, adjustments);

        // PercentagesOut lives in department_shift_entries (new table); patch each day.
        Dictionary<DateOnly, decimal> percentagesOutByDate = new();
        Dictionary<DateOnly, decimal> vubaNetByDate = new();
        if (_departmentId != 0)
        {
            foreach (var e in _db.ListDepartmentShiftEntries(_departmentId, start, end))
            {
                percentagesOutByDate[e.Date] = percentagesOutByDate.GetValueOrDefault(e.Date) + e.PercentagesOut;
                vubaNetByDate[e.Date] = vubaNetByDate.GetValueOrDefault(e.Date) + (e.VubaVubaNetReceived ?? 0m);
            }
        }
        daily = daily.Select(d => d with {
            PercentagesOut = percentagesOutByDate.GetValueOrDefault(d.Date),
            VubaVubaNet = vubaNetByDate.ContainsKey(d.Date) ? vubaNetByDate[d.Date] : d.VubaVubaNet
        }).ToList();
        var rows = new List<CafeMonthlyRow>();

        foreach (var d in daily)
        {
            var row = new CafeMonthlyRow(_db, d.Date)
            {
                DailySales = d.DailySales,
                DailyPayouts = d.DailyPayouts,
                Over = d.Over,
                Short = d.Short,
                Deposited = d.Deposited,
                VisaBk = d.VisaTotal,
                Equity = 0m,
                Bpr = 0m,
                AmafiInkoko = d.AmafiInkoko,
                VubaVubaNet = d.VubaVubaNet,
                Delivery = d.Delivery,
            };
            row.LoadAdjustments();
            rows.Add(row);
        }

        CafeMonthlyRow? total = null;
        if (rows.Count > 0)
        {
            total = new CafeMonthlyRow(_db, end)
            {
                IsTotalRow = true,
                LabelOverride = "TOTAL",
                DailySales = rows.Sum(r => r.DailySales),
                DailyPayouts = rows.Sum(r => r.DailyPayouts),
                Over = rows.Sum(r => r.Over),
                Short = rows.Sum(r => r.Short),
                Deposited = rows.Sum(r => r.Deposited),
                VisaBk = rows.Sum(r => r.VisaBk),
                Equity = rows.Sum(r => r.Equity),
                Bpr = rows.Sum(r => r.Bpr),
                AmafiInkoko = rows.Sum(r => r.AmafiInkoko),
                VubaVubaNet = rows.Sum(r => r.VubaVubaNet),
                Delivery = rows.Sum(r => r.Delivery),
            };
            total.ExpensesText = rows.Sum(r => r.Expenses).ToString("0");
            total.ExtraIncomeText = rows.Sum(r => r.ExtraIncome).ToString("0");
            total.StuffText = rows.Sum(r => r.Stuff).ToString("0");
            total.InhouseText = rows.Sum(r => r.Inhouse).ToString("0");
            total.AdvanceText = rows.Sum(r => r.Advance).ToString("0");
            total.Meaning = "";
        }

        return new CafeWeekSnapshot(start, end, rows, total, daily, adjustments, entries);
    }

    private WeeklySummaryViewModel BuildSummary(bool loadMomoChargesText)
    {
        var snapshot = EnsureSnapshot();
        var (momoCharges, weekExpensesAdjust) = _adjustments.GetCafeWeekAdjustments(snapshot.Start);
        IsMomoLocked = _adjustments.HasCafeWeekAdjustments(snapshot.Start);
        if (loadMomoChargesText)
        {
            MomoChargesText = FormatMoney(momoCharges);
        }

        var report = CafeReportCalculator.Week(snapshot.Start, snapshot.End, snapshot.DailyTotals, momoCharges, weekExpensesAdjust);
        var bankLines = BuildBankLines(snapshot.Entries);
        var salesDays = Math.Max(1, snapshot.DailyTotals.Count(d => d.DailySales != 0m));
        var payoutDays = Math.Max(1, snapshot.DailyTotals.Count(d => d.DailyPayouts != 0m));
        var grossDays = payoutDays;
        var weekIndex = ((snapshot.Start.Day - 1) / 7) + 1;

        return new WeeklySummaryViewModel
        {
            Title = $"CAFE WEEK {weekIndex}",
            TotalSales = report.TotalSales,
            AvgSalesPerDay = report.TotalSales / salesDays,
            TotalPayouts = report.TotalPayouts,
            AvgPayoutsPerDay = report.TotalPayouts / payoutDays,
            GrossProfits = report.GrossProfits,
            AvgGrossPerDay = report.GrossProfits / grossDays,
            Shorts = report.Shorts,
            MomoPayment = report.MomoPayment,
            PercentagesOut = report.PercentagesOut,
            ShowPercentagesOutLine = report.PercentagesOut != 0m,
            MomoCharges = momoCharges,
            TotalShortsAndMomo = report.TotalShortsAndMomo,
            MoneyDepositedPhone = report.MoneyDepositedPhone,
            BankLines = bankLines,
            VubaVuba = report.VubaVubaNet,
            Inhouse = report.Inhouse,
            ExtraIncome = report.ExtraIncome,
            ExpensesWeekly = report.ExpensesWeekly,
            Savings = report.Savings,
            NetProfits = report.NetProfits,
            Missing = report.Missing,
        };
    }

    private IReadOnlyList<WeeklySummaryLine> BuildBankLines(IReadOnlyList<ShiftEntry> entries)
    {
        var totals = new Dictionary<string, decimal>();
        foreach (var entry in entries.Where(e => e.Department == Department.Cafe))
        {
            totals["VISA BK"] = totals.GetValueOrDefault("VISA BK") + entry.Visa;
            totals["VISA BPR"] = totals.GetValueOrDefault("VISA BPR") + (entry.Bpr ?? 0m);
            totals["VISA EQUITY"] = totals.GetValueOrDefault("VISA EQUITY") + (entry.Equity ?? 0m);
        }

        return new[]
        {
            new WeeklySummaryLine { Label = "VISA BK", Value = totals.GetValueOrDefault("VISA BK"), Background = "#2E6B3E", Foreground = "#101010" },
            new WeeklySummaryLine { Label = "VISA BPR", Value = totals.GetValueOrDefault("VISA BPR"), Background = "#2E6B3E", Foreground = "#101010" },
            new WeeklySummaryLine { Label = "VISA EQUITY", Value = totals.GetValueOrDefault("VISA EQUITY"), Background = "#2E6B3E", Foreground = "#101010" },
        };
    }

    private void SaveMomoCharges()
    {
        if (IsMomoLocked)
        {
            SummaryMessage = "Locked. Unlock to edit.";
            return;
        }

        var snapshot = EnsureSnapshot();
        if (!TryParseMoney(MomoChargesText, out var momo))
        {
            SummaryMessage = "Invalid Advance value.";
            return;
        }

        var (_, existingExpensesWeekly) = _adjustments.GetCafeWeekAdjustments(snapshot.Start);
        _adjustments.UpsertCafeWeekAdjustments(snapshot.Start, momo, existingExpensesWeekly);
        SummaryMessage = "Saved.";
        IsMomoLocked = true;
        MomoChargesText = FormatMoney(momo);
        Refresh();
    }

    private void UnlockMomoCharges()
    {
        var snapshot = EnsureSnapshot();
        if (!_adjustments.HasCafeWeekAdjustments(snapshot.Start))
        {
            IsMomoLocked = false;
            return;
        }

        ConfirmDialogService.ConfirmUnlockManager(_db, () =>
        {
            IsMomoLocked = false;
            SummaryMessage = "Editing enabled.";
        });
    }

    private static string FormatMoney(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static bool TryParseMoney(string? text, out decimal value)
    {
        value = 0m;
        if (string.IsNullOrWhiteSpace(text)) return true;
        var trimmed = text.Trim();
        var styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint;
        if (decimal.TryParse(trimmed, styles, CultureInfo.CurrentCulture, out value)) return true;
        if (decimal.TryParse(trimmed, styles, CultureInfo.InvariantCulture, out value)) return true;
        return false;
    }

    private void SaveAllAdjustments()
    {
        foreach (var row in Rows.Where(r => !r.IsTotalRow))
        {
            row.SaveAdjustmentsCommand.Execute(null);
        }
        Refresh();
    }

    public void EnsureSummaryHidden()
    {
        IsSummaryVisible = false;
    }

    private void ExportPdf()
    {
        try
        {
            var snapshot = EnsureSnapshot();
            var deptName = string.IsNullOrWhiteSpace(ActiveDepartmentNameForExport) ? "Cafe" : ActiveDepartmentNameForExport;
            var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
            var companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
            var output = WeeklyPdfExporter.GetDefaultWeeklyOutputPath(companyName, deptName, snapshot.Start, snapshot.End);
            WeeklyPdfExporter.ExportCafe(output, companyName, companyLogoPath, deptName, snapshot.Start, snapshot.End, snapshot.DayRows, Summary ?? BuildSummary(loadMomoChargesText: true));
            ExportMessage = $"Saved PDF: {output}";
            ConfirmDialogService.ShowInfo("Export complete", output);
        }
        catch (Exception ex)
        {
            ExportMessage = "Export failed.";
            AppLog.Error("Cafe weekly PDF export failed", ex);
        }
    }

    public string ActiveDepartmentNameForExport { get; set; } = "Cafe";

    private sealed record CafeWeekSnapshot(
        DateOnly Start,
        DateOnly End,
        IReadOnlyList<CafeMonthlyRow> DayRows,
        CafeMonthlyRow? TotalRow,
        IReadOnlyList<CafeDayTotals> DailyTotals,
        IReadOnlyList<DayAdjustment> DayAdjustments,
        IReadOnlyList<ShiftEntry> Entries);
}
