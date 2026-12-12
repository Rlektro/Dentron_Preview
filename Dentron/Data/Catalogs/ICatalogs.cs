namespace Dentron.Data.Catalogs;

internal enum CatalogKind
{
    Clients,
    Doctors,
    Patients,
    Workers,
    Works
}

internal sealed record CatalogRow
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public decimal? DefaultDiscount { get; init; }
    public decimal? Price { get; init; }
    public string? Tag { get; init; }
    public bool IsArchived { get; init; }
}

internal interface ICatalogs
{
    Task<IReadOnlyList<CatalogRow>> GetRowsAsync(CatalogKind kind);
    Task<int> SaveAsync(CatalogKind kind, CatalogRow row);
    Task SetArchivedAsync(CatalogKind kind, int id, bool archived);
}
