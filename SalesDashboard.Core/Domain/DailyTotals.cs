namespace SalesDashboard.Core.Domain;

public sealed record DailyTotals
{
    public Department Department { get; init; }
    public DateOnly Date { get; init; }

    public decimal Sales { get; init; }
    public decimal Payouts { get; init; }
    public decimal Opening { get; init; }
    public decimal Over { get; init; }
    public decimal Short { get; init; }
    public decimal Deposits { get; init; }

    public decimal Coffee { get; init; }
    public decimal Delivery { get; init; }

    public decimal Visa { get; init; }
    public decimal Equity { get; init; }
    public decimal Bpr { get; init; }
    public decimal ImBank { get; init; }

    public decimal VubaVubaNetReceived { get; init; }
    public decimal AmafiInkoko { get; init; }
}
