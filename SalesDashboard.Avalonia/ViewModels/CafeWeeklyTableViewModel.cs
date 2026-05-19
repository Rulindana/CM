using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;
using System;
using System.Linq;
using System.Globalization;

namespace SalesDashboard.Avalonia;

public sealed class CafeWeeklyTableViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private DateTimeOffset _weekStart = DateTimeOffset.Now;
    private DateTimeOffset _weekEnd = DateTimeOffset.Now;
    private CafeMonthlyRow? _totalRow;
    private WeeklySummaryViewModel? _summary;
    private bool _isSummaryVisible;
    private string _momoChargesText = "0";
    private bool _isMomoLocked;
    private string _summaryMessage = "";
    private string _exportMessage = "";

    public CafeWeeklyTableViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
    {
        _db = db;
        _adjustments = adjustments;
        Rows = new ObservableCollection<CafeMonthlyRow>();
        RefreshCommand = new SimpleCommand(Refresh);
        SaveAllAdjustmentsCommand = new SimpleCommand(SaveAllAdjustments, () => Rows.Count > 0);
        SetThisWeekCommand = new SimpleCommand(SetThisWeek);
        ShowSummaryCommand = new SimpleCommand(() =>
        {
            Summary ??= CreateSummary();
            IsSummaryVisible = true;
        }, () => true);
        HideSummaryCommand = new SimpleCommand(() => IsSummaryVisible = false);
        SaveMomoChargesCommand = new SimpleCommand(SaveMomoCharges, () => Summary is not null);
        UnlockMomoChargesCommand = new SimpleCommand(UnlockMomoCharges, () => IsMomoLocked);
        ExportPdfCommand = new SimpleCommand(ExportPdf, () => Rows.Count > 0);
        SetThisWeek();
    }

    public DateTimeOffset WeekStart
    {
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
            if (ReferenceEquals(_summary, value)) return;
            _summary = value;
            RaisePropertyChanged();
            ShowSummaryCommand.RaiseCanExecuteChanged();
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

        var entries = _db.ListShiftEntries(Department.Cafe, start, end);

        Rows.Clear();
        TotalRow = null;
        Summary = null;
        SummaryMessage = "";
        var dayRows = new List<CafeMonthlyRow>();
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            var dayEntries = entries.Where(e => e.Date == d).ToList();
            decimal Sum(Func<ShiftEntry, decimal> f) => dayEntries.Sum(f);
            decimal SumN(Func<ShiftEntry, decimal?> f) => dayEntries.Sum(x => f(x) ?? 0m);

            var row = new CafeMonthlyRow(_db, d)
            {
                DailySales = Sum(x => x.Sales),
                DailyPayouts = Sum(x => x.Payouts),
                Over = Sum(x => x.Over),
                Short = Sum(x => x.Short),
                Deposited = Sum(x => x.Deposits),
                VisaBk = Sum(x => x.Visa),
                Equity = SumN(x => x.Equity),
                Bpr = SumN(x => x.Bpr),
                AmafiInkoko = SumN(x => x.AmafiInkoko),
                VubaVubaNet = SumN(x => x.VubaVubaNetReceived),
                Delivery = Sum(x => x.Delivery),
            };
            row.LoadAdjustments();
            Rows.Add(row);
            dayRows.Add(row);
        }

        if (dayRows.Count > 0)
        {
            var total = new CafeMonthlyRow(_db, end)
            {
                IsTotalRow = true,
                LabelOverride = "TOTAL",
                DailySales = dayRows.Sum(r => r.DailySales),
                DailyPayouts = dayRows.Sum(r => r.DailyPayouts),
                Over = dayRows.Sum(r => r.Over),
                Short = dayRows.Sum(r => r.Short),
                Deposited = dayRows.Sum(r => r.Deposited),
                VisaBk = dayRows.Sum(r => r.VisaBk),
                Equity = dayRows.Sum(r => r.Equity),
                Bpr = dayRows.Sum(r => r.Bpr),
                AmafiInkoko = dayRows.Sum(r => r.AmafiInkoko),
                VubaVubaNet = dayRows.Sum(r => r.VubaVubaNet),
                Delivery = dayRows.Sum(r => r.Delivery),
            };
            total.ExpensesText = dayRows.Sum(r => r.Expenses).ToString("0");
            total.ExtraIncomeText = dayRows.Sum(r => r.ExtraIncome).ToString("0");
            total.StuffText = dayRows.Sum(r => r.Stuff).ToString("0");
            total.InhouseText = dayRows.Sum(r => r.Inhouse).ToString("0");
            total.Meaning = "";
            TotalRow = total;
        }

        Summary = CreateSummary(loadMomoChargesText: true);
        SaveAllAdjustmentsCommand.RaiseCanExecuteChanged();
        SaveMomoChargesCommand.RaiseCanExecuteChanged();
        ExportPdfCommand.RaiseCanExecuteChanged();
    }

    private WeeklySummaryViewModel? CreateSummary(bool loadMomoChargesText)
    {
        var rows = Rows.ToList();
        var (weekStart, _) = GetWeekRange();
        var (momoCharges, _) = _adjustments.GetCafeWeekAdjustments(weekStart);
        IsMomoLocked = _adjustments.HasCafeWeekAdjustments(weekStart);
        if (loadMomoChargesText)
        {
            MomoChargesText = FormatMoney(momoCharges);
        }
        var dailySales = rows.Sum(r => r.DailySales);
        var over = rows.Sum(r => r.Over);
        var payouts = rows.Sum(r => r.DailyPayouts);
        var shorts = rows.Sum(r => r.Short);
        var vubaVubaNet = rows.Sum(r => r.VubaVubaNet);
        var percentagesOut = vubaVubaNet == 0m ? 0m : (vubaVubaNet * 18m / 82m);
        var extraIncome = rows.Sum(r => r.ExtraIncome);
        var inhouse = rows.Sum(r => r.Inhouse);
        var visaBk = rows.Sum(r => r.VisaBk);
        var visaBpr = rows.Sum(r => r.Bpr);
        var visaEquity = rows.Sum(r => r.Equity);
        // Match Excel + CafeReportCalculator intent:
        // deposited includes extra income, and savings considers vuba vuba net.
        var moneyDepositedPhone = rows.Sum(r => r.Deposited) + extraIncome;
        var expensesWeekly = rows.Sum(r => r.Expenses);
        var totalSales = dailySales + over + inhouse + extraIncome;
        var totalPayouts = payouts + shorts + momoCharges + percentagesOut;
        var grossProfits = totalSales - totalPayouts;
        var savings = moneyDepositedPhone + vubaVubaNet - expensesWeekly - momoCharges;
        var netProfits = savings;
        var missing = grossProfits - netProfits - expensesWeekly;

        static int CountNonZeroDays(IEnumerable<CafeMonthlyRow> weekRows, Func<CafeMonthlyRow, decimal> selector)
            => Math.Max(1, weekRows.Count(r => selector(r) != 0m));

        var salesDays = CountNonZeroDays(rows, r => r.DailySales);
        var payoutDays = CountNonZeroDays(rows, r => r.DailyPayouts);
        var grossDays = payoutDays;

        var titleWeek = ((weekStart.Day - 1) / 7) + 1;
	        return new WeeklySummaryViewModel
	        {
	            Title = $"CAFE WEEK {titleWeek}",
	            TotalSales = totalSales,
	            AvgSalesPerDay = totalSales / salesDays,
	            TotalPayouts = totalPayouts,
	            AvgPayoutsPerDay = totalPayouts / payoutDays,
	            GrossProfits = grossProfits,
	            AvgGrossPerDay = grossProfits / grossDays,
	            Shorts = shorts,
	            PercentagesOut = percentagesOut,
	            MomoCharges = momoCharges,
	            TotalShortsAndMomo = shorts + momoCharges + percentagesOut,
	            MoneyDepositedPhone = moneyDepositedPhone,
	            BankLines = new[]
	            {
	                new WeeklySummaryLine { Label = "VISA BK", Value = visaBk, Background = "#2E6B3E", Foreground = "#101010" },
	                new WeeklySummaryLine { Label = "VISA BPR", Value = visaBpr, Background = "#2E6B3E", Foreground = "#101010" },
	                new WeeklySummaryLine { Label = "VISA EQUITY", Value = visaEquity, Background = "#2E6B3E", Foreground = "#101010" },
	            },
	            VubaVuba = vubaVubaNet,
	            Inhouse = inhouse,
	            ExtraIncome = extraIncome,
	            ExpensesWeekly = expensesWeekly,
	            Savings = savings,
	            NetProfits = netProfits,
	            Missing = missing,
	        };
	    }

    private WeeklySummaryViewModel? CreateSummary() => CreateSummary(loadMomoChargesText: true);

    private void SaveMomoCharges()
    {
        if (IsMomoLocked)
        {
            SummaryMessage = "Locked. Unlock to edit.";
            return;
        }

        var (weekStart, _) = GetWeekRange();
        if (!TryParseMoney(MomoChargesText, out var momo))
        {
            SummaryMessage = "Invalid MoMo Charges value.";
            return;
        }

        var (_, existingExpensesWeekly) = _adjustments.GetCafeWeekAdjustments(weekStart);
        _adjustments.UpsertCafeWeekAdjustments(weekStart, momo, existingExpensesWeekly);
        SummaryMessage = "Saved.";
        IsMomoLocked = true;
        MomoChargesText = FormatMoney(momo);
        Summary = CreateSummary(loadMomoChargesText: false);
    }

    private void UnlockMomoCharges()
    {
        var (weekStart, _) = GetWeekRange();
        if (!_adjustments.HasCafeWeekAdjustments(weekStart))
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

    private static string FormatMoney(decimal value) => value.ToString("0", CultureInfo.InvariantCulture);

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
            var start = DateOnly.FromDateTime(WeekStart.DateTime);
            var end = DateOnly.FromDateTime(WeekEnd.DateTime);
            if (end < start) (start, end) = (end, start);
            if (end.DayNumber - start.DayNumber != 6) end = start.AddDays(6);

            var deptName = string.IsNullOrWhiteSpace(ActiveDepartmentNameForExport) ? "Cafe" : ActiveDepartmentNameForExport;
            var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
            var output = WeeklyPdfExporter.GetDefaultWeeklyOutputPath(companyName, deptName, start, end);
            WeeklyPdfExporter.ExportCafe(output, deptName, start, end, Rows.ToList(), Summary ?? CreateSummary()!);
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
}
