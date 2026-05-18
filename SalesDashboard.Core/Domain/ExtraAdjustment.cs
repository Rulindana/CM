namespace SalesDashboard.Core.Domain;

public sealed record ExtraAdjustment
{
    public Department Department { get; init; }
    public DateOnly Date { get; init; }
    public ExtraKind Kind { get; init; }

    public decimal Deposited { get; init; }
    public decimal Expenses { get; init; }
}

