namespace SalesDashboard.Core.Domain;

public sealed record DepartmentShiftEntry
{
    public long DepartmentId { get; init; }
    public DateOnly Date { get; init; }
    public int ShiftIndex { get; init; } // 0..1 for now

    public decimal Sales { get; init; }
    public decimal Payouts { get; init; }
    public decimal Opening { get; init; }
    public decimal Over { get; init; }
    public decimal Short { get; init; }
    public decimal Deposits { get; init; }

    public decimal Coffee { get; init; }
    public decimal Delivery { get; init; }

    public decimal Visa { get; init; }
    public decimal? VisaEquity { get; init; }
    public decimal? VisaBpr { get; init; }

    public decimal? Equity { get; init; }
    public decimal? Bpr { get; init; }
    public decimal? ImBank { get; init; }

    public decimal? VubaVubaNetReceived { get; init; }
    public decimal? AmafiInkoko { get; init; }
    public decimal PercentagesOut { get; init; }

    // Per-day adjustments (duplicated per shift_index for simplicity)
    public decimal Expenses { get; init; }
    public decimal ExtraIncome { get; init; }
    public decimal Stuff { get; init; }
    public decimal Inhouse { get; init; }
    public string? Meaning { get; init; }

    // Cafe workbook fields (kept optional/zero for other departments).
    public decimal Advance { get; init; }
    public decimal Staff { get; init; }
    public decimal Apartment { get; init; }
    public string? Reason { get; init; }
    public decimal DepositsCode { get; init; }
    public decimal DepositsMomo { get; init; }
}
