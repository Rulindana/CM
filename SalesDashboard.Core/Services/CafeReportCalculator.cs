using SalesDashboard.Core.Domain;

namespace SalesDashboard.Core.Services;

public sealed record CafeDayTotals
{
    public DateOnly Date { get; init; }

    public decimal DailySales { get; init; }
    public decimal DailyPayouts { get; init; }
    public decimal Over { get; init; }
    public decimal Short { get; init; }
    public decimal MomoPayment { get; init; }
    public decimal Deposited { get; init; }

    public decimal VisaTotal { get; init; }
    public decimal VubaVubaNet { get; init; }
    public decimal PercentagesOut { get; init; }
    public decimal AmafiInkoko { get; init; }
    public decimal Delivery { get; init; }

    public decimal Expenses { get; init; }
    public decimal ExtraIncome { get; init; }
    public decimal Stuff { get; init; }
    public decimal Inhouse { get; init; }
    public string? Meaning { get; init; }
}

public sealed record CafeWeekReport
{
    public DateOnly Start { get; init; }
    public DateOnly End { get; init; }

    public decimal DailySales { get; init; }
    public decimal DailyPayouts { get; init; }
    public decimal Over { get; init; }
    public decimal Shorts { get; init; }
    public decimal ExtraIncome { get; init; }
    public decimal Inhouse { get; init; }

    public decimal TotalSales { get; init; }
    public decimal TotalPayouts { get; init; }
    public decimal GrossProfits => TotalSales - Shorts - PercentagesOut - TotalPayouts;

    public decimal MomoPayment { get; init; }
    public decimal MomoCharges { get; init; }
    public decimal PercentagesOut { get; init; }
    public decimal TotalShortsAndMomo => Shorts + PercentagesOut;

    public decimal MoneyDepositedPhone { get; init; }
    public decimal ExpensesWeekly { get; init; }
    public decimal Savings => MoneyDepositedPhone + VubaVubaNet - ExpensesWeekly + ExtraIncome;
    public decimal NetProfits => VisaTotal + MoneyDepositedPhone + Inhouse;

    public decimal VisaTotal { get; init; }
    public decimal VubaVubaNet { get; init; }
    public decimal Missing => GrossProfits - ExpensesWeekly - NetProfits;
}

public sealed record CafeMonthReport
{
    public DateOnly Start { get; init; }
    public DateOnly End { get; init; }
    public int DaysInMonth { get; init; }

    public decimal TotalSales { get; init; }
    public decimal TotalPayouts { get; init; }
    public decimal GrossProfits => TotalSales - Shorts - PercentagesOut - TotalPayouts;

    public decimal Shorts { get; init; }
    public decimal MomoPayment { get; init; }
    public decimal MomoCharges { get; init; }
    public decimal PercentagesOut { get; init; }

    public decimal MoneyDepositedPhone { get; init; }
    public decimal ExpensesWeekly { get; init; }
    public decimal ExtraIncome { get; init; }
    public decimal Savings => MoneyDepositedPhone + VubaVubaNet - ExpensesWeekly + ExtraIncome;
    public decimal Inhouse { get; init; }

    public decimal Rent { get; init; }
    public decimal Payroll { get; init; }
    public decimal NetProfits { get; init; }

    public decimal VisaTotal { get; init; }
    public decimal VubaVubaNet { get; init; }
    public decimal Missing => GrossProfits - ExpensesWeekly - NetProfits;

    public decimal AvgSalesPerDay => DaysInMonth <= 0 ? 0 : TotalSales / DaysInMonth;
    public decimal AvgPayoutsPerDay => DaysInMonth <= 0 ? 0 : TotalPayouts / DaysInMonth;
    public decimal AvgGrossPerDay => DaysInMonth <= 0 ? 0 : GrossProfits / DaysInMonth;
}

public sealed record CafeYearReport
{
    public int Year { get; init; }
    public int DaysInYear { get; init; }

    public decimal TotalSales { get; init; }
    public decimal TotalPayouts { get; init; }
    public decimal GrossProfits => TotalSales - Shorts - PercentagesOut - TotalPayouts;

    public decimal Shorts { get; init; }
    public decimal MomoPayment { get; init; }
    public decimal MomoCharges { get; init; }
    public decimal PercentagesOut { get; init; }
    public decimal ExtraIncome { get; init; }

    public decimal MoneyDepositedPhone { get; init; }
    public decimal ExpensesWeekly { get; init; }
    public decimal Savings => MoneyDepositedPhone + VubaVubaNet - ExpensesWeekly + ExtraIncome;
    public decimal Inhouse { get; init; }

    public decimal Rent { get; init; }
    public decimal Payroll { get; init; }
    public decimal NetProfits { get; init; }

    public decimal VisaTotal { get; init; }
    public decimal VubaVubaNet { get; init; }
    public decimal Missing { get; init; }
}

public static class CafeReportCalculator
{
    public static IReadOnlyList<CafeDayTotals> BuildDailyTotals(
        DateOnly start,
        DateOnly end,
        IEnumerable<ShiftEntry> entries,
        IEnumerable<DayAdjustment> adjustments)
    {
        if (end < start) (start, end) = (end, start);

        var adjustmentByDate = adjustments
            .Where(a => a.Department == Department.Cafe && a.Date >= start && a.Date <= end)
            .ToDictionary(a => a.Date, a => a);

        var byDate = entries
            .Where(e => e.Department == Department.Cafe && e.Date >= start && e.Date <= end)
            .GroupBy(e => e.Date)
            .ToDictionary(g => g.Key, g => g.ToList());

        var results = new List<CafeDayTotals>();
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            byDate.TryGetValue(d, out var dayEntries);
            dayEntries ??= new List<ShiftEntry>();

            var adj = adjustmentByDate.TryGetValue(d, out var a) ? a : null;

            decimal Sum(Func<ShiftEntry, decimal> f) => dayEntries.Sum(f);
            decimal SumN(Func<ShiftEntry, decimal?> f) => dayEntries.Sum(x => f(x) ?? 0m);

            results.Add(new CafeDayTotals
            {
                Date = d,
                DailySales = Sum(x => x.Sales),
                DailyPayouts = Sum(x => x.Payouts),
                Over = Sum(x => x.Over),
                Short = Sum(x => x.Short),
                MomoPayment = adj?.DepositsMomo ?? 0m,
                Deposited = Sum(x => x.Deposits),
                VisaTotal = Sum(x => x.Visa) + SumN(x => x.Equity) + SumN(x => x.Bpr),
                VubaVubaNet = SumN(x => x.VubaVubaNetReceived),
                PercentagesOut = Sum(x => x.PercentagesOut),
                AmafiInkoko = SumN(x => x.AmafiInkoko),
                Delivery = Sum(x => x.Delivery),
                Expenses = adj?.Expenses ?? 0m,
                ExtraIncome = adj?.ExtraIncome ?? 0m,
                Stuff = adj?.Stuff ?? 0m,
                Inhouse = adj?.Inhouse ?? 0m,
                Meaning = adj?.Meaning,
            });
        }

        return results;
    }

    public static CafeWeekReport Week(
        DateOnly start,
        DateOnly end,
        IReadOnlyList<CafeDayTotals> daily,
        decimal momoCharges,
        decimal expensesWeekly)
    {
        if (end < start) (start, end) = (end, start);
        var relevant = daily.Where(d => d.Date >= start && d.Date <= end).ToList();

        var visa = relevant.Sum(x => x.VisaTotal);
        var vuba = relevant.Sum(x => x.VubaVubaNet);

        var percentagesOut = relevant.Sum(x => x.PercentagesOut);
        var moneyDepositedPhone = relevant.Sum(x => x.Deposited) + relevant.Sum(x => x.ExtraIncome);
        var totalSales = relevant.Sum(x => x.DailySales + x.Over + x.ExtraIncome);
        var totalPayouts = relevant.Sum(x => x.DailyPayouts);

        return new CafeWeekReport
        {
            Start = start,
            End = end,
            DailySales = relevant.Sum(x => x.DailySales),
            DailyPayouts = relevant.Sum(x => x.DailyPayouts),
            Over = relevant.Sum(x => x.Over),
            Shorts = relevant.Sum(x => x.Short),
            ExtraIncome = relevant.Sum(x => x.ExtraIncome),
            Inhouse = relevant.Sum(x => x.Inhouse),
            TotalSales = totalSales,
            TotalPayouts = totalPayouts,
            MomoPayment = relevant.Sum(x => x.MomoPayment),
            MomoCharges = momoCharges,
            PercentagesOut = percentagesOut,
            MoneyDepositedPhone = moneyDepositedPhone,
            ExpensesWeekly = expensesWeekly + momoCharges,
            VisaTotal = visa,
            VubaVubaNet = vuba,
        };
    }

    public static CafeMonthReport Month(
        int year,
        int month,
        IReadOnlyList<CafeWeekReport> weeks,
        decimal rent,
        decimal payroll)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var daysInMonth = DateTime.DaysInMonth(year, month);

        var totalSales = weeks.Sum(w => w.TotalSales);
        var totalPayouts = weeks.Sum(w => w.TotalPayouts);
        var shorts = weeks.Sum(w => w.Shorts);
        var momoPayment = weeks.Sum(w => w.MomoPayment);
        var momo = weeks.Sum(w => w.MomoCharges);
        var deposited = weeks.Sum(w => w.MoneyDepositedPhone);
        var expensesWeekly = weeks.Sum(w => w.ExpensesWeekly);
        var inhouse = weeks.Sum(w => w.Inhouse);
        var visa = weeks.Sum(w => w.VisaTotal);
        var vuba = weeks.Sum(w => w.VubaVubaNet);

        return new CafeMonthReport
        {
            Start = start,
            End = end,
            DaysInMonth = daysInMonth,
            TotalSales = totalSales,
            TotalPayouts = totalPayouts,
            Shorts = shorts,
            MomoPayment = momoPayment,
            MomoCharges = momo,
            PercentagesOut = weeks.Sum(w => w.PercentagesOut),
            ExtraIncome = weeks.Sum(w => w.ExtraIncome),
            MoneyDepositedPhone = deposited,
            ExpensesWeekly = expensesWeekly,
            Inhouse = inhouse,
            Rent = rent,
            Payroll = payroll,
            VisaTotal = visa,
            VubaVubaNet = vuba,
        };
    }

    public static CafeYearReport Year(int year, IReadOnlyList<CafeMonthReport> months)
    {
        var daysInYear = DateTime.IsLeapYear(year) ? 366 : 365;
        return new CafeYearReport
        {
            Year = year,
            DaysInYear = daysInYear,
            TotalSales = months.Sum(m => m.TotalSales),
            TotalPayouts = months.Sum(m => m.TotalPayouts),
            Shorts = months.Sum(m => m.Shorts),
            MomoPayment = months.Sum(m => m.MomoPayment),
            MomoCharges = months.Sum(m => m.MomoCharges),
            PercentagesOut = months.Sum(m => m.PercentagesOut),
            ExtraIncome = months.Sum(m => m.ExtraIncome),
            MoneyDepositedPhone = months.Sum(m => m.MoneyDepositedPhone),
            ExpensesWeekly = months.Sum(m => m.ExpensesWeekly),
            Inhouse = months.Sum(m => m.Inhouse),
            Rent = months.Sum(m => m.Rent),
            Payroll = months.Sum(m => m.Payroll),
            NetProfits = months.Sum(m => m.NetProfits),
            VisaTotal = months.Sum(m => m.VisaTotal),
            VubaVubaNet = months.Sum(m => m.VubaVubaNet),
            Missing = months.Sum(m => m.Missing),
        };
    }
}
