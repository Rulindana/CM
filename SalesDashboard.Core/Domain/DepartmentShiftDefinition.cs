namespace SalesDashboard.Core.Domain;

public sealed record DepartmentShiftDefinition
{
    public long DepartmentId { get; init; }
    public int ShiftIndex { get; init; }
    public string Name { get; init; } = "";
    public bool Enabled { get; init; } = true;
}
