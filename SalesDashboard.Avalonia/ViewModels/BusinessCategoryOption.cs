using SalesDashboard.Core.Domain;

namespace SalesDashboard.Avalonia;

public sealed record BusinessCategoryOption(BusinessCategory Value, string DisplayName);

public static class BusinessCategoryOptions
{
    public static readonly BusinessCategoryOption[] All = new[]
    {
        new BusinessCategoryOption(BusinessCategory.RestaurantCoffee, "Restaurant & Coffee"),
        new BusinessCategoryOption(BusinessCategory.HotelApartment, "Hotel & Apartment"),
        new BusinessCategoryOption(BusinessCategory.Shop, "Shop"),
    };
}
