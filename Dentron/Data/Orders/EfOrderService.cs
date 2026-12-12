using Dentron.Models;
using Microsoft.EntityFrameworkCore;

namespace Dentron.Data.Orders
{
    internal class EfOrderService : IOrderService
    {
        private readonly IDbContextFactory<DentronDbContext> _contextFactory;
        public EfOrderService(IDbContextFactory<DentronDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<IReadOnlyList<OrderListRow>> GetListAsync(OrderFilter filter, CancellationToken ct = default)
        {
            using var context = _contextFactory.CreateDbContext();
            IQueryable<Order> query = context.Orders;

            query = filter.State switch
            {
                OrderStateFilter.Active => query.Where(order => order.ClosedDate == null),
                OrderStateFilter.Closed => query.Where(order => order.ClosedDate != null),
                _ => query
            };

            var search = filter.Search.Trim().ToUpperInvariant();
            if (search.Length > 0)
            {
                query = query.Where(order =>
                    order.Number.ToUpper().Contains(search) ||
                    order.Client.Name.ToUpper().Contains(search) ||
                    order.Doctor.FullName.ToUpper().Contains(search) ||
                    order.Patient.FullName.ToUpper().Contains(search));
            }

            return await query
                .OrderByDescending(order => order.OrderId)
                .Select(order => new OrderListRow
                {
                    OrderId = order.OrderId,
                    Version = order.Version,
                    Number = order.Number,
                    OrderDate = order.OrderDate,

                    Client = order.Client.Name,
                    ClientId = order.ClientId,
                    Doctor = order.Doctor.FullName,
                    Patient = order.Patient.FullName,

                    DueDate = order.DueDate,
                    ClosedDate = order.ClosedDate,
                    PaidDate = order.PaidDate,

                    Status = order.Status.Name,
                    Total = OrderPricing.Total(
                        order.Positions.Sum(position => (decimal?)(position.Count * position.Price)) ?? 0m,
                        order.Discount)
                })
                .ToListAsync(ct);
        }
    }
}
