namespace SalesDashboard.Avalonia;

public sealed record TotalsRow
{
    public string Label { get; init; } = "TOTAL";

    public decimal Sales { get; init; }
    public decimal Payouts { get; init; }
    public decimal Over { get; init; }
    public decimal Short { get; init; }
    public decimal Deposits { get; init; }

    public decimal Visa { get; init; }
    public decimal Coffee { get; init; }
    public decimal Delivery { get; init; }

    public decimal VubaVubaNet { get; init; }
    public decimal Equity { get; init; }
    public decimal Bpr { get; init; }
    public decimal ImBank { get; init; }
}

