namespace Dentron.Data.Orders;

internal static class OrderPricing
{
    public static decimal Total(decimal subtotal, decimal? discount) =>
        subtotal * (1m - (discount ?? 0m) / 100m);
}
