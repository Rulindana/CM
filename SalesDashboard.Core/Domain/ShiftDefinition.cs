namespace SalesDashboard.Core.Domain;

public sealed record ShiftDefinition
{
    public long Id { get; init; }
    public string Name { get; init; } = "";
    public int SortOrder { get; init; }
    public bool Active { get; init; } = true;
}

