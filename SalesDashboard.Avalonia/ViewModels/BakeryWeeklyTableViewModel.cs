using System.Collections.ObjectModel;
using System.Globalization;
using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;
using SalesDashboard.Storage;

namespace SalesDashboard.Avalonia;

public sealed class BakeryWeeklyTableViewModel : NotifyBase
{
    private readonly SqliteAppDb _db;
    private readonly ReportAdjustmentsDb _adjustments;
    private long _departmentId;
    private string _departmentName = "";
    private DateTimeOffset _weekStart = DateTimeOffset.Now;
    private DateTimeOffset _weekEnd = DateTimeOffset.Now;
    private BakeryMonthlyRow? _totalRow;
    private WeeklySummaryViewModel? _summary;
    private bool _isSummaryVisible;
    private string _momoChargesText = "0";
    private bool _isMomoLocked;
    private string _summaryMessage = "";
    private string _exportMessage = "";
    private BakeryWeekSnapshot? _snapshot;

    public BakeryWeeklyTableViewModel(SqliteAppDb db, ReportAdjustmentsDb adjustments)
    {
        _db = db;
        _adjustments = adjustments;
        Rows = new ObservableCollection<BakeryMonthlyRow>();
        BankColumns = new ObservableCollection<BankColumn>();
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
        set
        {
            if (_departmentId == value) return;
            _departmentId = value;
            RaisePropertyChanged();
            Refresh();
        }
    }

    public string DepartmentName
    {
        get => _departmentName;
        set
        {
            var next = value ?? "";
            if (_departmentName == next) return;
            _departmentName = next;
            RaisePropertyChanged();
        }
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

    public ObservableCollection<BakeryMonthlyRow> Rows { get; }
    public ObservableCollection<BankColumn> BankColumns { get; }

    public BakeryMonthlyRow? TotalRow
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
            RaisePropertyChanged(nameof(HasSummary));
            RaisePropertyChanged(nameof(SummaryTitle));
            ShowSummaryCommand.RaiseCanExecuteChanged();
            SaveMomoChargesCommand.RaiseCanExecuteChanged();
        }
    }

    public SimpleCommand UnlockMomoChargesCommand { get; }
    public bool HasSummary => Summary is not null;
    public string SummaryTitle => Summary?.Title ?? "(null)";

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
        if (DepartmentId == 0)
        {
            Rows.Clear();
            BankColumns.Clear();
            TotalRow = null;
            Summary = null;
            MomoChargesText = "0";
            SummaryMessage = "";
            SaveAllAdjustmentsCommand.RaiseCanExecuteChanged();
            ExportPdfCommand.RaiseCanExecuteChanged();
            RaisePropertyChanged(nameof(RangeLabel));
            return;
        }

        var (start, end) = GetWeekRange();
        RaisePropertyChanged(nameof(RangeLabel));
        _snapshot = LoadSnapshot(start, end);

        Rows.Clear();
        BankColumns.Clear();
        foreach (var bank in _snapshot.Banks)
        {
            BankColumns.Add(bank);
        }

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

    private BakeryWeekSnapshot EnsureSnapshot()
    {
        var (start, end) = GetWeekRange();
        if (_snapshot is not null && _snapshot.Start == start && _snapshot.End == end)
        {
            return _snapshot;
        }

        _snapshot = LoadSnapshot(start, end);
        return _snapshot;
    }

    private BakeryWeekSnapshot LoadSnapshot(DateOnly start, DateOnly end)
    {
        var entries = _db.ListDepartmentShiftEntries(DepartmentId, start, end).ToList();
        var banks = _db.ListBanks(DepartmentId).Where(b => b.Id != 0).ToList();
        var bankColumns = banks.Select(b => new BankColumn { Id = b.Id, Name = b.Name }).ToList();
        var weekBankTotals = new Dictionary<DateOnly, Dictionary<long, decimal>>();
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            var dict = new Dictionary<long, decimal>();
            foreach (var p in _db.ListShiftBankPayments(DepartmentId, d, 0))
            {
                dict[p.BankId] = dict.GetValueOrDefault(p.BankId) + p.Amount;
            }
            foreach (var p in _db.ListShiftBankPayments(DepartmentId, d, 1))
            {
                dict[p.BankId] = dict.GetValueOrDefault(p.BankId) + p.Amount;
            }
            weekBankTotals[d] = dict;
        }

        var dayRows = new List<BakeryMonthlyRow>();
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            var dayEntries = entries.Where(e => e.Date == d).ToList();
            decimal Sum(Func<DepartmentShiftEntry, decimal> f) => dayEntries.Sum(f);
            decimal SumN(Func<DepartmentShiftEntry, decimal?> f) => dayEntries.Sum(x => f(x) ?? 0m);

            var row = new BakeryMonthlyRow(_db, DepartmentId, d)
            {
                // AM sales = Sales + Opening (start amount), PM sales = Sales - Opening
                DailySales = dayEntries.Sum(x => x.ShiftIndex == 0 ? x.Sales + x.Opening : x.Sales - x.Opening),
                DailyPayouts = Sum(x => x.Payouts),
                Over = Sum(x => x.Over),
                Short = Sum(x => x.Short),
                PercentagesOut = Sum(x => x.PercentagesOut),
                Deposited = Sum(x => x.Deposits),
                Expenses = Sum(x => x.Expenses),
                Inhouse = Sum(x => x.Inhouse),
                VisaBk = Sum(x => x.Visa),
                VisaEquity = SumN(x => x.VisaEquity),
                VisaBpr = SumN(x => x.VisaBpr),
                Coffee = 0m,
                Delivery = Sum(x => x.Delivery),
                Equity = SumN(x => x.Equity),
                Bpr = SumN(x => x.Bpr),
                AmafiInkoko = SumN(x => x.AmafiInkoko),
                VubaVubaNetReceived = SumN(x => x.VubaVubaNetReceived),
            };
            row.SetBankCells(banks.Select(b => new BakeryMonthlyRow.BankCell
            {
                BankId = b.Id,
                BankName = b.Name,
                Amount = weekBankTotals[d].GetValueOrDefault(b.Id),
            }));
            row.LoadAdjustments();
            dayRows.Add(row);
        }

        BakeryMonthlyRow? total = null;
        if (dayRows.Count > 0)
        {
            total = new BakeryMonthlyRow(_db, DepartmentId, end)
            {
                IsTotalRow = true,
                LabelOverride = "TOTAL",
                DailySales = dayRows.Sum(r => r.DailySales),
                DailyPayouts = dayRows.Sum(r => r.DailyPayouts),
                Over = dayRows.Sum(r => r.Over),
                Short = dayRows.Sum(r => r.Short),
                PercentagesOut = dayRows.Sum(r => r.PercentagesOut),
                Deposited = dayRows.Sum(r => r.Deposited),
                VisaBk = dayRows.Sum(r => r.VisaBk),
                VisaEquity = dayRows.Sum(r => r.VisaEquity),
                VisaBpr = dayRows.Sum(r => r.VisaBpr),
                Coffee = 0m,
                Delivery = dayRows.Sum(r => r.Delivery),
                Equity = dayRows.Sum(r => r.Equity),
                Bpr = dayRows.Sum(r => r.Bpr),
                AmafiInkoko = dayRows.Sum(r => r.AmafiInkoko),
                VubaVubaNetReceived = dayRows.Sum(r => r.VubaVubaNetReceived),
            };
            total.ExpensesText = dayRows.Sum(r => r.Expenses).ToString("0");
            total.ExtraIncomeText = dayRows.Sum(r => r.ExtraIncome).ToString("0");
            total.StuffText = dayRows.Sum(r => r.Stuff).ToString("0");
            total.InhouseText = dayRows.Sum(r => r.Inhouse).ToString("0");
            total.AdvanceText = dayRows.Sum(r => r.Advance).ToString("0");
            total.DepositsMomoText = dayRows.Sum(r => r.DepositsMomo).ToString("0");
            total.Meaning = "";
            total.SetBankCells(banks.Select(b => new BakeryMonthlyRow.BankCell
            {
                BankId = b.Id,
                BankName = b.Name,
                Amount = dayRows.Sum(r => r.BankCells.FirstOrDefault(c => c.BankId == b.Id)?.Amount ?? 0m),
            }));
        }

        return new BakeryWeekSnapshot(start, end, dayRows, total, bankColumns, entries);
    }

    private WeeklySummaryViewModel BuildSummary(bool loadMomoChargesText)
    {
        var snapshot = EnsureSnapshot();
        var (momoCharges, weekExpensesAdjust) = _adjustments.GetWeekAdjustments(DepartmentId, snapshot.Start);
        IsMomoLocked = _adjustments.HasWeekAdjustments(DepartmentId, snapshot.Start);
        if (loadMomoChargesText)
        {
            MomoChargesText = FormatMoney(momoCharges);
        }

        var rows = snapshot.DayRows;
        var dailySales = rows.Sum(r => r.DailySales);
        var payouts = rows.Sum(r => r.DailyPayouts);
        var over = rows.Sum(r => r.Over);
        var shorts = rows.Sum(r => r.Short);
        var percentagesOut = rows.Sum(r => r.PercentagesOut);
        var moneyDepositedPhone = rows.Sum(r => r.Deposited);
        var expensesWeekly = rows.Sum(r => r.Expenses) + weekExpensesAdjust;
        var extraIncome = rows.Sum(r => r.ExtraIncome);
        var inhouse = rows.Sum(r => r.Inhouse);
        var bankLines = BuildBankSummaryLines(snapshot.DayRows, snapshot.Banks);
        var totalVisa = bankLines.Sum(x => x.Value);
        var vuba = rows.Sum(r => r.VubaVubaNetReceived);

        // Formulas:
        // ① Total Sales        = Daily Sales + Over + Extra Income - Inhouse
        // ② Total Payouts      = sum of Payouts
        // ③ Gross Profits      = Total Sales - Shorts - PercentagesOut - Total Payouts
        // ④ Total Daily Dep.   = Deposited + Extra Income
        // ⑤ Total Exp/Weekly   = Expenses (weekly adj) + MomoCharges (Advance Staff)
        // ⑥ Savings            = Total Daily Deposited + VubaVuba Net - Total Expenses/Weekly
        // ⑦ Net Profits        = Visa Total + Total Daily Deposited
        // ⑧ Missing            = Gross Profits - Total Expenses/Weekly - Net Profits
        var dailyCharges = rows.Sum(r => r.DepositsMomo);
        var totalSales = dailySales + over + extraIncome - inhouse;
        var totalPayouts = payouts;
        var grossProfits = totalSales - shorts - percentagesOut - totalPayouts;
        var totalDailyDeposited = moneyDepositedPhone + extraIncome;
        var vubaNet = vuba;
        var totalExpensesWeekly = expensesWeekly + momoCharges;
        var savings = totalDailyDeposited + vubaNet - totalExpensesWeekly;
        var netProfits = totalVisa + totalDailyDeposited;
        var missing = grossProfits - totalExpensesWeekly - netProfits;

        static int CountNonZeroDays(IEnumerable<BakeryMonthlyRow> weekRows, Func<BakeryMonthlyRow, decimal> selector)
            => Math.Max(1, weekRows.Count(r => selector(r) != 0m));

        var salesDays = CountNonZeroDays(rows, r => r.DailySales);
        var payoutDays = CountNonZeroDays(rows, r => r.DailyPayouts);
        var grossDays = payoutDays;
        var weekIndex = ((snapshot.Start.Day - 1) / 7) + 1;
        var titleName = string.IsNullOrWhiteSpace(DepartmentName) ? "DEPARTMENT" : DepartmentName.Trim();

        return new WeeklySummaryViewModel
        {
            Title = $"{titleName} WEEK {weekIndex}".ToUpperInvariant(),
            TotalSales = totalSales,
            AvgSalesPerDay = totalSales / salesDays,
            TotalPayouts = totalPayouts,
            AvgPayoutsPerDay = totalPayouts / payoutDays,
            GrossProfits = grossProfits,
            AvgGrossPerDay = grossProfits / grossDays,
            Shorts = shorts,
            PercentagesOut = percentagesOut,
            MomoCharges = momoCharges,
            MomoPayment = dailyCharges,
            TotalShortsAndMomo = shorts + percentagesOut + momoCharges,
            MoneyDepositedPhone = totalDailyDeposited,
            BankLines = bankLines,
            VubaVuba = vuba,
            Inhouse = inhouse,
            ExtraIncome = extraIncome,
            ExpensesWeekly = totalExpensesWeekly,
            Savings = savings,
            NetProfits = netProfits,
            Missing = missing,
        };
    }

    private IReadOnlyList<WeeklySummaryLine> BuildBankSummaryLines(IReadOnlyList<BakeryMonthlyRow> rows, IReadOnlyList<BankColumn> banks)
    {
        var totalsById = new Dictionary<long, decimal>();
        foreach (var row in rows)
        {
            foreach (var cell in row.BankCells)
            {
                totalsById[cell.BankId] = totalsById.GetValueOrDefault(cell.BankId) + cell.Amount;
            }
        }

        var lines = new List<WeeklySummaryLine>();
        foreach (var bank in banks)
        {
            lines.Add(new WeeklySummaryLine
            {
                Label = bank.Name.ToUpperInvariant(),
                Value = totalsById.GetValueOrDefault(bank.Id),
                Background = "#2E6B3E",
                Foreground = "#101010",
            });
        }
        return lines;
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

        var (_, existingExpensesWeekly) = _adjustments.GetWeekAdjustments(DepartmentId, snapshot.Start);
        _adjustments.UpsertWeekAdjustments(DepartmentId, snapshot.Start, momo, existingExpensesWeekly);
        SummaryMessage = "Saved.";
        IsMomoLocked = true;
        MomoChargesText = FormatMoney(momo);
        Refresh();
    }

    private void UnlockMomoCharges()
    {
        var snapshot = EnsureSnapshot();
        if (!_adjustments.HasWeekAdjustments(DepartmentId, snapshot.Start))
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
            var start = snapshot.Start;
            var end = snapshot.End;
            var deptName = string.IsNullOrWhiteSpace(ActiveDepartmentNameForExport) ? "Bakery" : ActiveDepartmentNameForExport;
            var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
            var companyLogoPath = _db.GetSetting("company.logo.path") ?? "";
            var output = WeeklyPdfExporter.GetDefaultWeeklyOutputPath(companyName, deptName, start, end);
            WeeklyPdfExporter.ExportBakery(output, companyName, companyLogoPath, deptName, start, end, snapshot.DayRows, Summary ?? BuildSummary(loadMomoChargesText: true));
            ExportMessage = $"Saved PDF: {output}";
            ConfirmDialogService.ShowInfo("Export complete", output);
        }
        catch (Exception ex)
        {
            ExportMessage = "Export failed.";
            AppLog.Error("Bakery weekly PDF export failed", ex);
        }
    }

    public string ActiveDepartmentNameForExport { get; set; } = "Bakery";

    public sealed class BankColumn
    {
        public long Id { get; init; }
        public string Name { get; init; } = "";
    }

    private sealed record BakeryWeekSnapshot(
        DateOnly Start,
        DateOnly End,
        IReadOnlyList<BakeryMonthlyRow> DayRows,
        BakeryMonthlyRow? TotalRow,
        IReadOnlyList<BankColumn> Banks,
        IReadOnlyList<DepartmentShiftEntry> Entries);
}
