using System.Collections.ObjectModel;
using SalesDashboard.Core.Domain;
using SalesDashboard.Storage;
using System;
using System.Globalization;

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
            Summary ??= CreateSummary();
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
            if (ReferenceEquals(_summary, value)) return;
            _summary = value;
            RaisePropertyChanged();
            RaisePropertyChanged(nameof(HasSummary));
            RaisePropertyChanged(nameof(SummaryTitle));
            ShowSummaryCommand.RaiseCanExecuteChanged();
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

        var entries = _db.ListDepartmentShiftEntries(DepartmentId, start, end);

        Rows.Clear();
        TotalRow = null;
        Summary = null;
        SummaryMessage = "";
        var dayRows = new List<BakeryMonthlyRow>();
        var banks = _db.ListBanks(DepartmentId).Where(b => b.Id != 0).ToList();
        BankColumns.Clear();
        foreach (var b in banks)
        {
            BankColumns.Add(new BankColumn { Id = b.Id, Name = b.Name });
        }
        var weekBankTotals = new Dictionary<DateOnly, Dictionary<long, decimal>>();
        for (var bd = start; bd <= end; bd = bd.AddDays(1))
        {
            var dict = new Dictionary<long, decimal>();
            foreach (var p in _db.ListShiftBankPayments(DepartmentId, bd, 0))
            {
                dict[p.BankId] = dict.GetValueOrDefault(p.BankId) + p.Amount;
            }
            foreach (var p in _db.ListShiftBankPayments(DepartmentId, bd, 1))
            {
                dict[p.BankId] = dict.GetValueOrDefault(p.BankId) + p.Amount;
            }
            weekBankTotals[bd] = dict;
        }

        for (var d = start; d <= end; d = d.AddDays(1))
        {
            var dayEntries = entries.Where(e => e.Date == d).ToList();
            decimal Sum(Func<DepartmentShiftEntry, decimal> f) => dayEntries.Sum(f);
            decimal SumN(Func<DepartmentShiftEntry, decimal?> f) => dayEntries.Sum(x => f(x) ?? 0m);

            var row = new BakeryMonthlyRow(_db, DepartmentId, d)
            {
                DailySales = Sum(x => x.Sales),
                DailyPayouts = Sum(x => x.Payouts),
                Over = Sum(x => x.Over),
                Short = Sum(x => x.Short),
                Deposited = Sum(x => x.Deposits),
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
            row.SetBankCells(banks.Where(b => b.Id != 0).Select(b => new BakeryMonthlyRow.BankCell
            {
                BankId = b.Id,
                BankName = b.Name,
                Amount = weekBankTotals[d].GetValueOrDefault(b.Id),
            }));
            row.LoadAdjustments();
            dayRows.Add(row);
            Rows.Add(row);
        }

        if (dayRows.Count > 0)
        {
            var total = new BakeryMonthlyRow(_db, DepartmentId, end)
            {
                IsTotalRow = true,
                LabelOverride = "TOTAL",
                DailySales = dayRows.Sum(r => r.DailySales),
                DailyPayouts = dayRows.Sum(r => r.DailyPayouts),
                Over = dayRows.Sum(r => r.Over),
                Short = dayRows.Sum(r => r.Short),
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
            total.Meaning = "";
            total.SetBankCells(banks.Where(b => b.Id != 0).Select(b => new BakeryMonthlyRow.BankCell
            {
                BankId = b.Id,
                BankName = b.Name,
                Amount = dayRows.Sum(r => r.BankCells.FirstOrDefault(c => c.BankId == b.Id)?.Amount ?? 0m),
            }));
            TotalRow = total;
        }

        Summary = CreateSummary(loadMomoChargesText: true);
        SaveAllAdjustmentsCommand.RaiseCanExecuteChanged();
        SaveMomoChargesCommand.RaiseCanExecuteChanged();
        ExportPdfCommand.RaiseCanExecuteChanged();
    }

    public sealed class BankColumn
    {
        public long Id { get; init; }
        public string Name { get; init; } = "";
    }

    private WeeklySummaryViewModel? CreateSummary(bool loadMomoChargesText)
    {
        var rows = Rows.ToList();
        var (weekStart, _) = GetWeekRange();
        var (momoCharges, _) = _adjustments.GetWeekAdjustments(DepartmentId, weekStart);
        IsMomoLocked = _adjustments.HasWeekAdjustments(DepartmentId, weekStart);
        if (loadMomoChargesText)
        {
            MomoChargesText = FormatMoney(momoCharges);
        }
        var dailySales = rows.Sum(r => r.DailySales);
        var payouts = rows.Sum(r => r.DailyPayouts);
        var over = rows.Sum(r => r.Over);
        var shorts = rows.Sum(r => r.Short);
        var moneyDepositedPhone = rows.Sum(r => r.Deposited);
        var expensesWeekly = rows.Sum(r => r.Expenses);
        var extraIncome = rows.Sum(r => r.ExtraIncome);
        var inhouse = rows.Sum(r => r.Inhouse);
        var coffee = 0m;
        var bankLines = BuildBankSummaryLines(rows);
        var totalVisa = bankLines.Sum(x => x.Value);
        var vuba = rows.Sum(r => r.VubaVubaNetReceived);

        // Match Excel (BAKERY sheet, Week formulas):
        // total_sales = daily_sales + over + inhouse + extra_income - coffee
        // total_payouts/daily = payouts + shorts + momo
        // gross_profits = total_sales - total_payouts
        // savings = deposited + extra_income - expenses - momo
        // net_profits = savings
        // missing = gross_profits - net_profits - equity_bank - visa - expenses
        var totalSales = dailySales + over + inhouse + extraIncome - coffee;
        var totalPayouts = payouts + shorts + momoCharges;
        var grossProfits = totalSales - totalPayouts;
        var savings = moneyDepositedPhone + extraIncome - expensesWeekly - momoCharges;
        var netProfits = savings;
        var missing = grossProfits - netProfits - totalVisa - expensesWeekly;

        static int CountNonZeroDays(IEnumerable<BakeryMonthlyRow> weekRows, Func<BakeryMonthlyRow, decimal> selector)
            => Math.Max(1, weekRows.Count(r => selector(r) != 0m));

        var salesDays = CountNonZeroDays(rows, r => r.DailySales);
        var payoutDays = CountNonZeroDays(rows, r => r.DailyPayouts);
        var grossDays = payoutDays;

        var weekIndex = ((weekStart.Day - 1) / 7) + 1;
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
            PercentagesOut = 0m,
            MomoCharges = momoCharges,
            TotalShortsAndMomo = shorts + momoCharges,
            MoneyDepositedPhone = moneyDepositedPhone,
            BankLines = bankLines,
            VubaVuba = vuba,
            Inhouse = inhouse,
            ExtraIncome = extraIncome,
            ExpensesWeekly = expensesWeekly,
            Savings = savings,
            NetProfits = netProfits,
            Missing = missing,
        };
    }

    private IReadOnlyList<WeeklySummaryLine> BuildBankSummaryLines(IReadOnlyList<BakeryMonthlyRow> rows)
    {
        // Preserve the bank order from the Banks master list.
        var banks = _db.ListBanks(DepartmentId).Where(b => b.Id != 0).ToList();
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

        var (_, existingExpensesWeekly) = _adjustments.GetWeekAdjustments(DepartmentId, weekStart);
        _adjustments.UpsertWeekAdjustments(DepartmentId, weekStart, momo, existingExpensesWeekly);
        SummaryMessage = "Saved.";
        IsMomoLocked = true;
        MomoChargesText = FormatMoney(momo);
        Summary = CreateSummary(loadMomoChargesText: false);
    }

    private void UnlockMomoCharges()
    {
        var (weekStart, _) = GetWeekRange();
        if (!_adjustments.HasWeekAdjustments(DepartmentId, weekStart))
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

            var deptName = string.IsNullOrWhiteSpace(ActiveDepartmentNameForExport) ? "Bakery" : ActiveDepartmentNameForExport;
            var companyName = _db.GetSetting("company.name") ?? "LedgrFlow";
            var output = WeeklyPdfExporter.GetDefaultWeeklyOutputPath(companyName, deptName, start, end);
            WeeklyPdfExporter.ExportBakery(output, deptName, start, end, Rows.ToList(), Summary ?? CreateSummary()!);
            ExportMessage = $"Saved PDF: {output}";
            ConfirmDialogService.ShowInfo("Export complete", output);
        }
        catch (Exception ex)
        {
            ExportMessage = "Export failed.";
            AppLog.Error("Bakery weekly PDF export failed", ex);
        }
    }

    // Set by MainWindowViewModel when switching departments.
    public string ActiveDepartmentNameForExport { get; set; } = "Bakery";
}
