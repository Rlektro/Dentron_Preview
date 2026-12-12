namespace Dentron.Data.Orders;

internal sealed record OrderFilter
{
    public OrderStateFilter State { get; init; } = OrderStateFilter.All;

    public string Search { get; init; } = string.Empty;
}
