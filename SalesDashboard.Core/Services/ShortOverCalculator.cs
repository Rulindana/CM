namespace SalesDashboard.Core.Services;

public static class ShortOverCalculator
{
    public static (decimal over, decimal @short) FromDifference(decimal difference)
        => difference >= 0m ? (0m, difference) : (-difference, 0m);
}

