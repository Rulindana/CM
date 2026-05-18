using SalesDashboard.Core.Domain;

namespace SalesDashboard.Core.Services;

public static class DailyTotalsCalculator
{
    public static DailyTotals Sum(Department department, DateOnly date, IEnumerable<ShiftEntry> shifts)
    {
        var relevant = shifts.Where(s => s.Department == department && s.Date == date);

        decimal SumOrZero(Func<ShiftEntry, decimal> selector) => relevant.Sum(selector);
        decimal SumNullable(Func<ShiftEntry, decimal?> selector) => relevant.Sum(x => selector(x) ?? 0m);

        return new DailyTotals
        {
            Department = department,
            Date = date,
            Sales = SumOrZero(x => x.Sales),
            Payouts = SumOrZero(x => x.Payouts),
            Opening = SumOrZero(x => x.Opening),
            Over = SumOrZero(x => x.Over),
            Short = SumOrZero(x => x.Short),
            Deposits = SumOrZero(x => x.Deposits),
            Coffee = SumOrZero(x => x.Coffee),
            Delivery = SumOrZero(x => x.Delivery),
            Visa = SumOrZero(x => x.Visa),
            Equity = SumNullable(x => x.Equity),
            Bpr = SumNullable(x => x.Bpr),
            ImBank = SumNullable(x => x.ImBank),
            VubaVubaNetReceived = SumNullable(x => x.VubaVubaNetReceived),
            AmafiInkoko = SumNullable(x => x.AmafiInkoko),
        };
    }
}

