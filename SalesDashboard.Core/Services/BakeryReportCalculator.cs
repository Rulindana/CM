using SalesDashboard.Core.Domain;

namespace SalesDashboard.Core.Services;

public sealed record BakeryDayTotals
{
    public DateOnly Date { get; init; }

    public decimal DailySales { get; init; }
    public decimal DailyPayouts { get; init; }
    public decimal Over { get; init; }
    public decimal Short { get; init; }
    public decimal Deposited { get; init; }
    public decimal VisaTotal { get; init; }
    public decimal Coffee { get; init; }
    public decimal Delivery { get; init; }

    public decimal Expenses { get; init; }
    public decimal ExtraIncome { get; init; }
    public decimal Stuff { get; init; }
    public decimal Inhouse { get; init; }
    public string? Meaning { get; init; }
}

public sealed record BakeryWeekReport
{
    public DateOnly Start { get; init; }
    public DateOnly End { get; init; }
    public int DaysInPeriod { get; init; }

    public decimal TotalSales { get; init; }
    public decimal TotalPayouts { get; init; }
    public decimal GrossProfits => TotalSales - Shorts - PercentagesOut - TotalPayouts;

    public decimal Shorts { get; init; }
    public decimal PercentagesOut { get; init; }
    public decimal MomoCharges { get; init; }
    public decimal ShortsAndMomo => Shorts + MomoCharges;

    public decimal MoneyDepositedPhone { get; init; }
    public decimal Inhouse { get; init; }
    public decimal ExpensesWeekly { get; init; }
    public decimal Savings => MoneyDepositedPhone - ExpensesWeekly;
    public decimal NetProfits => VisaTotal + MoneyDepositedPhone;

    public decimal VisaTotal { get; init; }
    public decimal Missing => GrossProfits - ExpensesWeekly - NetProfits;
}

public sealed record BakeryMonthReport
{
    public DateOnly Start { get; init; }
    public DateOnly End { get; init; }
    public int DaysInMonth { get; init; }

    public decimal TotalSales { get; init; }
    public decimal TotalPayouts { get; init; }
    public decimal GrossProfits => TotalSales - Shorts - PercentagesOut - TotalPayouts;

    public decimal Shorts { get; init; }
    public decimal PercentagesOut { get; init; }
    public decimal MomoCharges { get; init; }
    public decimal ShortsAndMomo => Shorts + MomoCharges;

    public decimal MoneyDepositedPhone { get; init; }
    public decimal Inhouse { get; init; }
    public decimal ExpensesWeekly { get; init; }
    public decimal Savings => MoneyDepositedPhone - ExpensesWeekly;

    public decimal Rent { get; init; }
    public decimal Payroll { get; init; }
    public decimal NetProfits => VisaTotal + MoneyDepositedPhone;

    public decimal VisaTotal { get; init; }
    public decimal Missing => GrossProfits - ExpensesWeekly - NetProfits;

    public decimal AvgSalesPerDay => DaysInMonth <= 0 ? 0 : TotalSales / DaysInMonth;
    public decimal AvgPayoutsPerDay => DaysInMonth <= 0 ? 0 : TotalPayouts / DaysInMonth;
    public decimal AvgGrossPerDay => DaysInMonth <= 0 ? 0 : GrossProfits / DaysInMonth;
}

public sealed record BakeryYearReport
{
    public int Year { get; init; }
    public int DaysInYear { get; init; }

    public decimal TotalSales { get; init; }
    public decimal TotalPayouts { get; init; }
    public decimal GrossProfits => TotalSales - Shorts - PercentagesOut - TotalPayouts;

    public decimal Shorts { get; init; }
    public decimal PercentagesOut { get; init; }
    public decimal MomoCharges { get; init; }
    public decimal ShortsAndMomo => Shorts + MomoCharges;

    public decimal MoneyDepositedPhone { get; init; }
    public decimal ExpensesWeekly { get; init; }
    public decimal Savings => MoneyDepositedPhone - ExpensesWeekly;
    public decimal Inhouse { get; init; }

    public decimal Rent { get; init; }
    public decimal Payroll { get; init; }
    public decimal NetProfits => VisaTotal + MoneyDepositedPhone;

    public decimal VisaTotal { get; init; }
    public decimal Missing => GrossProfits - ExpensesWeekly - NetProfits;

    public decimal AvgSalesPerDay => DaysInYear <= 0 ? 0 : TotalSales / DaysInYear;
    public decimal AvgPayoutsPerDay => DaysInYear <= 0 ? 0 : TotalPayouts / DaysInYear;
    public decimal AvgGrossPerDay => DaysInYear <= 0 ? 0 : GrossProfits / DaysInYear;
}

public static class BakeryReportCalculator
{
    public static IReadOnlyList<BakeryDayTotals> BuildDailyTotals(
        DateOnly start,
        DateOnly end,
        IEnumerable<ShiftEntry> entries,
        IEnumerable<DayAdjustment> adjustments)
    {
        if (end < start) (start, end) = (end, start);

        var adjustmentByDate = adjustments
            .Where(a => a.Department == Department.Bakery && a.Date >= start && a.Date <= end)
            .ToDictionary(a => a.Date, a => a);

        var byDate = entries
            .Where(e => e.Department == Department.Bakery && e.Date >= start && e.Date <= end)
            .GroupBy(e => e.Date)
            .ToDictionary(g => g.Key, g => g.ToList());

        var results = new List<BakeryDayTotals>();
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            byDate.TryGetValue(d, out var dayEntries);
            dayEntries ??= new List<ShiftEntry>();

            var adj = adjustmentByDate.TryGetValue(d, out var a) ? a : null;

            decimal Sum(Func<ShiftEntry, decimal> f) => dayEntries.Sum(f);
            decimal SumN(Func<ShiftEntry, decimal?> f) => dayEntries.Sum(x => f(x) ?? 0m);

            results.Add(new BakeryDayTotals
            {
                Date = d,
                DailySales = Sum(x => x.Sales),
                DailyPayouts = Sum(x => x.Payouts),
                Over = Sum(x => x.Over),
                Short = Sum(x => x.Short),
                Deposited = Sum(x => x.Deposits),
                VisaTotal = Sum(x => x.Visa) + SumN(x => x.VisaEquity) + SumN(x => x.VisaBpr),
                Coffee = 0m,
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

    public static BakeryWeekReport Week(
        DateOnly start,
        DateOnly end,
        IReadOnlyList<BakeryDayTotals> daily,
        decimal momoCharges,
        decimal expensesWeekly)
    {
        if (end < start) (start, end) = (end, start);

        var relevant = daily.Where(d => d.Date >= start && d.Date <= end).ToList();
        var days = (end.DayNumber - start.DayNumber) + 1;

        var totalSales = relevant.Sum(x => x.DailySales + x.Over + x.ExtraIncome - x.Inhouse);
        var totalPayouts = relevant.Sum(x => x.DailyPayouts);
        var moneyDepositedPhone = relevant.Sum(x => x.Deposited + x.ExtraIncome);
        var inhouse = relevant.Sum(x => x.Inhouse);
        var visa = relevant.Sum(x => x.VisaTotal);

        return new BakeryWeekReport
        {
            Start = start,
            End = end,
            DaysInPeriod = days,
            TotalSales = totalSales,
            TotalPayouts = totalPayouts,
            Shorts = relevant.Sum(x => x.Short),
            PercentagesOut = 0m, // Bakery does not currently track PercentagesOut per shift
            MomoCharges = momoCharges,
            MoneyDepositedPhone = moneyDepositedPhone,
            Inhouse = inhouse,
            ExpensesWeekly = expensesWeekly + momoCharges,
            VisaTotal = visa,
        };
    }

    public static BakeryMonthReport Month(
        int year,
        int month,
        IReadOnlyList<BakeryWeekReport> weeks,
        decimal rent,
        decimal payroll)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        var daysInMonth = DateTime.DaysInMonth(year, month);

        var totalSales = weeks.Sum(w => w.TotalSales);
        var totalPayouts = weeks.Sum(w => w.TotalPayouts);
        var shorts = weeks.Sum(w => w.Shorts);
        var momo = weeks.Sum(w => w.MomoCharges);
        var deposited = weeks.Sum(w => w.MoneyDepositedPhone);
        var inhouse = weeks.Sum(w => w.Inhouse);
        var expensesWeekly = weeks.Sum(w => w.ExpensesWeekly);
        var visa = weeks.Sum(w => w.VisaTotal);

        return new BakeryMonthReport
        {
            Start = start,
            End = end,
            DaysInMonth = daysInMonth,
            TotalSales = totalSales,
            TotalPayouts = totalPayouts,
            Shorts = shorts,
            PercentagesOut = weeks.Sum(w => w.PercentagesOut),
            MomoCharges = momo,
            MoneyDepositedPhone = deposited,
            Inhouse = inhouse,
            ExpensesWeekly = expensesWeekly,
            Rent = rent,
            Payroll = payroll,
            VisaTotal = visa,
        };
    }

    public static BakeryYearReport Year(int year, IReadOnlyList<BakeryMonthReport> months)
    {
        var daysInYear = DateTime.IsLeapYear(year) ? 366 : 365;

        var totalSales = months.Sum(m => m.TotalSales);
        var totalPayouts = months.Sum(m => m.TotalPayouts);
        var shorts = months.Sum(m => m.Shorts);
        var momo = months.Sum(m => m.MomoCharges);
        var deposited = months.Sum(m => m.MoneyDepositedPhone);
        var expensesWeekly = months.Sum(m => m.ExpensesWeekly);
        var rent = months.Sum(m => m.Rent);
        var payroll = months.Sum(m => m.Payroll);
        var net = months.Sum(m => m.NetProfits);
        var visa = months.Sum(m => m.VisaTotal);
        var missing = months.Sum(m => m.Missing);

        return new BakeryYearReport
        {
            Year = year,
            DaysInYear = daysInYear,
            TotalSales = totalSales,
            TotalPayouts = totalPayouts,
            Shorts = shorts,
            PercentagesOut = months.Sum(m => m.PercentagesOut),
            MomoCharges = momo,
            MoneyDepositedPhone = deposited,
            Inhouse = months.Sum(m => m.Inhouse),
            ExpensesWeekly = expensesWeekly,
            Rent = rent,
            Payroll = payroll,
            VisaTotal = visa,
        };
    }
}
