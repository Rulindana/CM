using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace SalesDashboard.Avalonia;

public sealed class IntEqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null || parameter is null) return false;
        if (!int.TryParse(value.ToString(), out var a)) return false;
        if (!int.TryParse(parameter.ToString(), out var b)) return false;
        return a == b;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

