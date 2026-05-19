using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace SalesDashboard.Avalonia;

public sealed class RowNumberConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is int i) return (i + 1).ToString(culture);
        return value;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value;
    }
}

