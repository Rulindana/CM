using System;
using System.Globalization;
using System.Linq;
using Avalonia.Data.Converters;
using SalesDashboard.Core.Domain;

namespace SalesDashboard.Avalonia;

public sealed class BusinessCategoryOptionConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null) return null;
        var code = value.ToString();
        if (string.IsNullOrWhiteSpace(code)) return null;
        var parsed = Enum.TryParse<BusinessCategory>(code, ignoreCase: true, out var category)
            ? category
            : BusinessCategory.RestaurantCoffee;
        var option = BusinessCategoryOptions.All.FirstOrDefault(x => x.Value == parsed) ?? BusinessCategoryOptions.All[0];
        if (targetType == typeof(string))
        {
            return option.DisplayName;
        }

        return option;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is BusinessCategoryOption option)
        {
            return option.Value.ToString();
        }

        return value?.ToString();
    }
}
