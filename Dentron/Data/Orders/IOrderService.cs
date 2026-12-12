namespace Dentron.Data.Orders
{
    internal interface IOrderService
    {
        Task<IReadOnlyList<OrderListRow>> GetListAsync(OrderFilter filter, CancellationToken ct = default);
    }
}
