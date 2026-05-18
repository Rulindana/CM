using SalesDashboard.Core.Domain;

namespace SalesDashboard.Core.Services;

public sealed record ReportSummary
{
    public Department Department { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }

    public decimal Sales { get; init; }
    public decimal Payouts { get; init; }
    public decimal Over { get; init; }
    public decimal Short { get; init; }
    public decimal Deposits { get; init; }
    public decimal Visa { get; init; }
    public decimal Coffee { get; init; }
    public decimal Delivery { get; init; }

    public decimal Equity { get; init; }
    public decimal Bpr { get; init; }
    public decimal ImBank { get; init; }

    public decimal VubaVubaNetReceived { get; init; }
    public decimal AmafiInkoko { get; init; }
}
