using SalesDashboard.Core.Domain;
using SalesDashboard.Core.Services;

var date = new DateOnly(2026, 5, 1);

var entries = new[]
{
    new ShiftEntry
    {
        Department = Department.Bakery,
        Date = date,
        Shift = ShiftType.AM,
        Sales = 365_400,
        Payouts = 36_500,
        Over = 0,
        Short = 3_852,
        Coffee = 107_500,
        Visa = 5_200,
        Delivery = 0,
        Deposits = 215_149,
    },
    new ShiftEntry
    {
        Department = Department.Bakery,
        Date = date,
        Shift = ShiftType.PM,
        Sales = 351_250,
        Payouts = 31_000,
        Over = 0,
        Short = 0,
        Coffee = 11_000,
        Visa = 0,
        Delivery = 0,
        Deposits = 306_449,
    },
};

var totals = DailyTotalsCalculator.Sum(Department.Bakery, date, entries);
Console.WriteLine($"Date: {totals.Date:yyyy-MM-dd} Dept: {totals.Department}");
Console.WriteLine($"Sales {totals.Sales:n0} Payouts {totals.Payouts:n0} Over {totals.Over:n0} Short {totals.Short:n0}");
Console.WriteLine($"Coffee {totals.Coffee:n0} Visa {totals.Visa:n0} Delivery {totals.Delivery:n0} Deposits {totals.Deposits:n0}");

