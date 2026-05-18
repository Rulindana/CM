namespace SalesDashboard.Avalonia;

public sealed record CustomTableRow
{
    public string Date { get; init; } = "";
    public decimal Sales { get; init; }
    public decimal Payouts { get; init; }
    public decimal Over { get; init; }
    public decimal Short { get; init; }
    public decimal Deposits { get; init; }
    public decimal Visa { get; init; }
    public decimal ImBank { get; init; }
    public decimal BprBank { get; init; }
    public decimal Equity { get; init; }
    public decimal Coffee { get; init; }
    public decimal Expenses { get; init; }
    public decimal ExtraIncome { get; init; }
    public decimal Stuff { get; init; }
    public decimal Inhouse { get; init; }
    public string Meaning { get; init; } = "";
    public decimal Gross => Sales - Payouts;
}
