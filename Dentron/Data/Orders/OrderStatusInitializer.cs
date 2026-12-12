using Dentron.Models;
using Microsoft.EntityFrameworkCore;

namespace Dentron.Data.Orders;

internal static class OrderStatusInitializer
{
    public static async Task InitializeAsync(DentronDbContext db)
    {
        var statuses = db.OrderStatuses;
        if (await statuses.AnyAsync(status => status.SystemCode == OrderStatus.ClosedCode))
            return;

        if (!await statuses.AnyAsync())
        {
            statuses.Add(new OrderStatus { Name = "Новый", Color = "#5278B8" });
            statuses.Add(new OrderStatus { Name = "В работе", Color = "#B87722" });
        }

        // При обновлении сохраняем ID и цвет прежнего статуса, если он не занят открытыми нарядами.
        var closed = await statuses
            .Where(status => status.Name == "Закрыт" && !status.IsArchived && status.SystemCode == null)
            .Where(status => !status.Orders.Any(order => order.ClosedDate == null))
            .OrderBy(status => status.Id)
            .FirstOrDefaultAsync();

        if (closed is null)
        {
            closed = new OrderStatus { Name = "Закрыт", Color = "#427B60" };
            statuses.Add(closed);
        }

        closed.MarkAsClosedStatus();
        await db.SaveChangesAsync();
    }
}
