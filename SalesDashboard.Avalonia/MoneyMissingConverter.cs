using System.Globalization;
using Avalonia.Data.Converters;

namespace SalesDashboard.Avalonia;

public sealed class MoneyMissingConverter : IMultiValueConverter
{
    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        // Convention:
        // - values[0..1] are Sales (AM, PM)
        // - values[2..] are all other money fields that should be subtracted from Sales
        var sales = Parse(values, 0) + Parse(values, 1);
        decimal subtract = 0m;
        for (var i = 2; i < values.Count; i++)
        {
            subtract += Parse(values, i);
        }

        var missing = sales - subtract;
        return missing.ToString("0.##", culture);
    }

    private static decimal Parse(IList<object?> values, int index)
    {
        if (index >= values.Count) return 0m;
        var s = values[index]?.ToString() ?? "";
        s = s.Trim().Replace(",", "");
        return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
    }
}
