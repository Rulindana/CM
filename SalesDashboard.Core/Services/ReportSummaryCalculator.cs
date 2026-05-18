using SalesDashboard.Core.Domain;

namespace SalesDashboard.Core.Services;

public static class ReportSummaryCalculator
{
    public static ReportSummary Sum(Department department, DateOnly start, DateOnly end, IEnumerable<ShiftEntry> entries)
    {
        if (end < start) (start, end) = (end, start);

        var relevant = entries.Where(e =>
            e.Department == department &&
            e.Date >= start &&
            e.Date <= end);

        decimal SumOrZero(Func<ShiftEntry, decimal> selector) => relevant.Sum(selector);
        decimal SumNullable(Func<ShiftEntry, decimal?> selector) => relevant.Sum(x => selector(x) ?? 0m);

        return new ReportSummary
        {
            Department = department,
            StartDate = start,
            EndDate = end,
            Sales = SumOrZero(x => x.Sales),
            Payouts = SumOrZero(x => x.Payouts),
            Over = SumOrZero(x => x.Over),
            Short = SumOrZero(x => x.Short),
            Deposits = SumOrZero(x => x.Deposits),
            Visa = SumOrZero(x => x.Visa),
            Coffee = SumOrZero(x => x.Coffee),
            Delivery = SumOrZero(x => x.Delivery),
            Equity = SumNullable(x => x.Equity),
            Bpr = SumNullable(x => x.Bpr),
            ImBank = SumNullable(x => x.ImBank),
            VubaVubaNetReceived = SumNullable(x => x.VubaVubaNetReceived),
            AmafiInkoko = SumNullable(x => x.AmafiInkoko),
        };
    }
}

