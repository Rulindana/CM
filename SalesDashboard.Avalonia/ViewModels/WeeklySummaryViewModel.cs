namespace SalesDashboard.Avalonia;

public sealed record WeeklySummaryLine
{
    public string Label { get; init; } = "";
    public decimal Value { get; init; }
    public decimal? Average { get; init; }
    public string Background { get; init; } = "Transparent";
    public string Foreground { get; init; } = "#E7EDF6";
}

public sealed class WeeklySummaryViewModel : NotifyBase
{
    private string _title = "Weekly Summary";
    private IReadOnlyList<WeeklySummaryLine>? _lines;

    public string Title
    {
        get => _title;
        set { _title = value; RaisePropertyChanged(); }
    }

    public decimal TotalSales { get; init; }
    public decimal AvgSalesPerDay { get; init; }
    public decimal TotalPayouts { get; init; }
    public decimal AvgPayoutsPerDay { get; init; }
    public decimal GrossProfits { get; init; }
    public decimal AvgGrossPerDay { get; init; }
    public decimal Shorts { get; init; }
    public decimal PercentagesOut { get; init; }
    public decimal MomoCharges { get; init; }
    public decimal TotalShortsAndMomo { get; init; }
    public decimal MoneyDepositedPhone { get; init; }
    public decimal VisaBk { get; init; }
    public decimal VisaBpr { get; init; }
    public decimal VisaEquity { get; init; }
    public decimal VubaVuba { get; init; }
    public decimal Inhouse { get; init; }
    public decimal ExtraIncome { get; init; }
    public decimal ExpensesWeekly { get; init; }
    public decimal Savings { get; init; }
    public decimal NetProfits { get; init; }
    public decimal Missing { get; init; }

    public IReadOnlyList<WeeklySummaryLine> Lines => _lines ??= BuildLines();

    public IReadOnlyList<WeeklySummaryLine> LeftLines
    {
        get
        {
            var lines = Lines;
            var mid = (lines.Count + 1) / 2;
            return lines.Take(mid).ToList();
        }
    }

    public IReadOnlyList<WeeklySummaryLine> RightLines
    {
        get
        {
            var lines = Lines;
            var mid = (lines.Count + 1) / 2;
            return lines.Skip(mid).ToList();
        }
    }

    private IReadOnlyList<WeeklySummaryLine> BuildLines()
    {
        var lines = new List<WeeklySummaryLine>
        {
            new() { Label = "TOTAL SALES", Value = TotalSales, Average = AvgSalesPerDay, Background = "#2E6B3E", Foreground = "#101010" },
            new() { Label = "TOTAL PAYOUTS/ DAILY", Value = TotalPayouts, Average = AvgPayoutsPerDay, Background = "#C49A2F", Foreground = "#101010" },
            new() { Label = "GROSS PROFITS", Value = GrossProfits, Average = AvgGrossPerDay, Background = "#1D4B8F" },
            new() { Label = "SHORT", Value = Shorts, Background = "#8B1C2A" },
            new() { Label = "PERCENTAGES OUT", Value = PercentagesOut, Background = "#8B1C2A" },
            new() { Label = "MOMO CHARGES", Value = MomoCharges, Background = "#8B1C2A" },
            new() { Label = "TOTAL", Value = TotalShortsAndMomo, Background = "#8B1C2A" },
            new() { Label = "VISA BK", Value = VisaBk, Background = "#2E6B3E", Foreground = "#101010" },
            new() { Label = "VISA BPR", Value = VisaBpr, Background = "#2E6B3E", Foreground = "#101010" },
            new() { Label = "VISA EQUITY", Value = VisaEquity, Background = "#2E6B3E", Foreground = "#101010" },
            new() { Label = "VUBA VUBA", Value = VubaVuba, Background = "#2E6B3E", Foreground = "#101010" },
            new() { Label = "INHOUSE", Value = Inhouse, Background = "#2E6B3E", Foreground = "#101010" },
            new() { Label = "MONEY RECEIVED TO CODE", Value = MoneyDepositedPhone, Background = "#2E6B3E", Foreground = "#101010" },
            new() { Label = "EXTRA INCOME", Value = ExtraIncome, Background = "#2E6B3E", Foreground = "#101010" },
            new() { Label = "EXPENSES/ WEEKLY", Value = ExpensesWeekly, Background = "#8B1C2A" },
            new() { Label = "SAVINGS", Value = Savings, Background = "#E0B84E", Foreground = "#101010" },
            new() { Label = "NET PROFITS", Value = NetProfits, Background = "#1D4B8F" },
            new() { Label = "MISSING", Value = Missing, Background = "#E0B84E", Foreground = "#101010" },
        };

        return lines;
    }
}
