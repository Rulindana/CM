namespace SalesDashboard.Core.Domain;

public sealed record DayAdjustment
{
    public Department Department { get; init; }
    public DateOnly Date { get; init; }

    public decimal Expenses { get; init; }
    public decimal ExtraIncome { get; init; }
    public decimal Stuff { get; init; }
    public decimal Inhouse { get; init; }
    public string? Meaning { get; init; }

    // Cafe-specific fields from the workbook (kept optional/zero for other departments).
    public decimal Advance { get; init; }
    public decimal Staff { get; init; }
    public decimal Apartment { get; init; }
    public string? Reason { get; init; }
    public decimal DepositsCode { get; init; }
    public decimal DepositsMomo { get; init; }
}
