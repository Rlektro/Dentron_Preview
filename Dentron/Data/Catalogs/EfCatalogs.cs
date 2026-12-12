using Dentron.Models;
using Microsoft.EntityFrameworkCore;

namespace Dentron.Data.Catalogs;

internal sealed class EfCatalogs : ICatalogs
{
    private readonly IDbContextFactory<DentronDbContext> _factory;

    public EfCatalogs(IDbContextFactory<DentronDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<CatalogRow>> GetRowsAsync(CatalogKind kind)
    {
        using var db = _factory.CreateDbContext();
        IQueryable<CatalogRow> query = kind switch
        {
            CatalogKind.Clients => db.Clients.Select(item => new CatalogRow
            {
                Id = item.Id,
                Name = item.Name,
                DefaultDiscount = item.DefaultDiscount,
                IsArchived = item.IsArchived
            }),
            CatalogKind.Doctors => db.Doctors.Select(item => new CatalogRow
            {
                Id = item.Id,
                Name = item.FullName,
                IsArchived = item.IsArchived
            }),
            CatalogKind.Patients => db.Patients.Select(item => new CatalogRow
            {
                Id = item.Id,
                Name = item.FullName
            }),
            CatalogKind.Workers => db.Workers.Select(item => new CatalogRow
            {
                Id = item.Id,
                Name = item.Name,
                IsArchived = item.IsArchived
            }),
            CatalogKind.Works => db.Works.Select(item => new CatalogRow
            {
                Id = item.Id,
                Name = item.Name,
                Price = item.Price,
                Tag = item.Tag,
                IsArchived = item.IsArchived
            }),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        var rows = await query.ToListAsync();
        return rows.OrderBy(row => row.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(row => row.Id).ToArray();
    }

    public async Task<int> SaveAsync(CatalogKind kind, CatalogRow row)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(row.Name);
        if (row.Price < 0)
            throw new ArgumentOutOfRangeException(nameof(row.Price));

        using var db = _factory.CreateDbContext();
        var name = row.Name.Trim();
        switch (kind)
        {
            case CatalogKind.Clients:
            {
                var item = await FindOrAddAsync(db.Clients, row.Id, () => new Client { Name = name });
                item.Name = name;
                item.DefaultDiscount = row.DefaultDiscount;
                await db.SaveChangesAsync();
                return item.Id;
            }
            case CatalogKind.Doctors:
            {
                var item = await FindOrAddAsync(db.Doctors, row.Id, () => new Doctor { FullName = name });
                item.FullName = name;
                await db.SaveChangesAsync();
                return item.Id;
            }
            case CatalogKind.Patients:
            {
                var item = await FindOrAddAsync(db.Patients, row.Id, () => new Patient { FullName = name });
                item.FullName = name;
                await db.SaveChangesAsync();
                return item.Id;
            }
            case CatalogKind.Workers:
            {
                var item = await FindOrAddAsync(db.Workers, row.Id, () => new Worker { Name = name });
                item.Name = name;
                await db.SaveChangesAsync();
                return item.Id;
            }
            case CatalogKind.Works:
            {
                var item = await FindOrAddAsync(db.Works, row.Id, () => new Work { Name = name });
                item.Name = name;
                item.Price = row.Price;
                item.Tag = row.Tag;
                await db.SaveChangesAsync();
                return item.Id;
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }
    }

    private static async Task<T> FindOrAddAsync<T>(DbSet<T> items, int id, Func<T> create) where T : class
    {
        if (id == 0)
            return items.Add(create()).Entity;

        return await items.FindAsync(id) ?? throw new InvalidOperationException("Запись удалена.");
    }

    public async Task SetArchivedAsync(CatalogKind kind, int id, bool archived)
    {
        using var db = _factory.CreateDbContext();
        int affected = kind switch
        {
            CatalogKind.Clients => await db.Clients.Where(item => item.Id == id)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.IsArchived, archived)),
            CatalogKind.Doctors => await db.Doctors.Where(item => item.Id == id)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.IsArchived, archived)),
            CatalogKind.Workers => await db.Workers.Where(item => item.Id == id)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.IsArchived, archived)),
            CatalogKind.Works => await db.Works.Where(item => item.Id == id)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.IsArchived, archived)),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        if (affected != 1)
            throw new InvalidOperationException("Запись удалена.");
    }
}
