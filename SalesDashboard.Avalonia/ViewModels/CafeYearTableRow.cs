namespace SalesDashboard.Avalonia;

public sealed record CafeYearTableRow
{
    public string Month { get; init; } = "";
    public decimal TotalSales { get; init; }
    public decimal TotalPayouts { get; init; }
    public decimal GrossProfits { get; init; }
    public decimal Savings { get; init; }
    public decimal NetProfits { get; init; }
    public decimal VubaVubaNet { get; init; }
    public decimal VisaTotal { get; init; }
    public decimal Missing { get; init; }
}

