namespace SalesDashboard.Core.Domain;

public sealed record InhouseEntry
{
    public long Id { get; init; }
    public Department Department { get; init; }
    public DateOnly Date { get; init; }
    public string Name { get; init; } = "";
    public decimal Amount { get; init; }
}

