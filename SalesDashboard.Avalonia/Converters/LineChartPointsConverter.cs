using Avalonia;
using Avalonia.Data.Converters;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SalesDashboard.Avalonia;

// Converts a sequence of numeric values into Polyline Points for a fixed chart size.
// Bind: Points="{Binding Values, Converter={StaticResource LineChartPoints}, ConverterParameter=420,120}"
public sealed class LineChartPointsConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not IEnumerable<double> series) return Array.Empty<Point>();
        var values = series.ToArray();
        if (values.Length == 0) return Array.Empty<Point>();

        var (width, height) = ParseSize(parameter);
        if (width <= 0 || height <= 0) return Array.Empty<Point>();

        var min = values.Min();
        var max = values.Max();
        if (Math.Abs(max - min) < 0.0000001)
        {
            // Flat line centered vertically.
            var y = height / 2.0;
            var stepX = values.Length == 1 ? 0 : width / (values.Length - 1);
            return values.Select((_, i) => new Point(i * stepX, y)).ToArray();
        }

        var range = max - min;
        var step = values.Length == 1 ? 0 : width / (values.Length - 1);
        var points = new Point[values.Length];
        for (var i = 0; i < values.Length; i++)
        {
            var x = i * step;
            // Higher values should be higher on the chart (smaller Y).
            var norm = (values[i] - min) / range;
            var y = height - (norm * height);
            points[i] = new Point(x, y);
        }
        return points;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static (double w, double h) ParseSize(object? parameter)
    {
        var text = parameter?.ToString() ?? "";
        var parts = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 2 &&
            double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var w) &&
            double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var h))
        {
            return (w, h);
        }
        return (0, 0);
    }
}

