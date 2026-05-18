using System.Globalization;
using Avalonia.Data.Converters;

namespace SalesDashboard.Avalonia;

public sealed class MoneyDiffConverter : IMultiValueConverter
{
    public object Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2) return "0";
        var a = Parse(values[0]);
        var b = Parse(values[1]);
        return (a - b).ToString("n0", culture);
    }

    private static decimal Parse(object? v)
    {
        var s = v?.ToString() ?? "";
        s = s.Trim().Replace(",", "");
        return decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
    }
}

