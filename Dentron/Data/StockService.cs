using Dentron.Models;
using Microsoft.EntityFrameworkCore;

namespace Dentron.Data;

internal record StockRow(int Id, string Name, string Unit, decimal Balance, decimal Value);
internal record Batch(int Id, string Label, decimal Available);
internal record StockData(StockRow[] Rows, MaterialMovement[] History, Dictionary<int, Batch[]> Batches);

internal sealed class StockService(IDbContextFactory<DentronDbContext> factory)
{
    public async Task<StockData> ReadAsync()
    {
        using var db = factory.CreateDbContext();
        var materials = await db.Materials.AsNoTracking().OrderBy(item => item.Name).ToArrayAsync();
        var history = await db.MaterialMovements.AsNoTracking().Include(item => item.Material)
            .OrderByDescending(item => item.MovementDate).ThenByDescending(item => item.Id).ToArrayAsync();
        var used = (await db.MaterialAllocations.AsNoTracking().ToArrayAsync()).ToLookup(item => item.ReceiptId);
        var batches = new Dictionary<int, Batch[]>();
        var rows = new List<StockRow>();
        var groups = history.ToLookup(item => item.MaterialId);
        foreach (var material in materials)
        {
            var movements = groups[material.Id];
            var available = new List<Batch>();
            decimal value = 0;
            foreach (var lot in movements.Reverse().Where(item => item.Quantity > 0))
            {
                decimal balance = lot.Quantity - used[lot.Id].Sum(item => item.Quantity);
                if (balance <= 0) continue;
                value += balance * lot.Price!.Value;
                available.Add(new Batch(lot.Id, $"{lot.MovementDate:dd.MM.yy} № {lot.Invoice} · {lot.Supplier} · {balance:0.###} × {lot.Price:N2}", balance));
            }
            batches[material.Id] = available.ToArray();
            rows.Add(new(material.Id, material.Name, material.Unit, movements.Sum(item => item.Quantity), value));
        }
        return new(rows.ToArray(), history, batches);
    }

    public async Task AddAsync(string name, string unit)
    {
        using var db = factory.CreateDbContext();
        db.Materials.Add(new Material { Name = name, Unit = unit });
        await db.SaveChangesAsync();
    }

    public async Task PostAsync(MaterialMovement movement, int? batchId, bool allowNegative)
    {
        using var db = factory.CreateDbContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var material = await db.Materials.SingleAsync(item => item.Id == movement.MaterialId);
        material.Version++;
        bool issue = movement.Quantity < 0;
        var previous = await db.MaterialMovements.Where(item => item.MaterialId == movement.MaterialId)
            .OrderBy(item => item.MovementDate).ThenBy(item => item.Id).ToListAsync();
        if (issue && !allowNegative && previous.Sum(item => item.Quantity) + movement.Quantity < 0)
            throw new InvalidOperationException("Недостаточно материала. Подтвердите отрицательный остаток.");
        var allocations = await db.MaterialAllocations.Where(item => item.Receipt.MaterialId == movement.MaterialId)
            .ToArrayAsync();
        var used = allocations.ToLookup(item => issue ? item.ReceiptId : item.IssueId);
        decimal remaining = Math.Abs(movement.Quantity);
        db.MaterialMovements.Add(movement);
        foreach (var other in previous)
        {
            if ((other.Quantity < 0) == issue || (issue && batchId.HasValue && other.Id != batchId)) continue;
            decimal available = Math.Abs(other.Quantity) - used[other.Id].Sum(item => item.Quantity);
            if (available <= 0) continue;
            decimal amount = Math.Min(remaining, available);
            db.MaterialAllocations.Add(new MaterialAllocation
            {
                Receipt = issue ? other : movement,
                Issue = issue ? movement : other,
                Quantity = amount
            });
            remaining -= amount;
            if (remaining == 0) break;
        }
        if (issue && batchId.HasValue && remaining > 0)
            throw new InvalidOperationException("В выбранной партии недостаточно материала. Выберите FIFO или другую партию.");
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
