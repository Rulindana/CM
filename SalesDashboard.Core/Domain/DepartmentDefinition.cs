namespace SalesDashboard.Core.Domain;

public sealed record DepartmentDefinition
{
    public long Id { get; init; }
    public string Name { get; init; } = "";
    public bool Active { get; init; } = true;
}

