namespace SalesDashboard.Avalonia;

public sealed record DailyMatrixRow
{
    public string Item { get; init; } = "";
    public decimal AM { get; init; }
    public decimal PM { get; init; }
    public decimal Total => AM + PM;
}

