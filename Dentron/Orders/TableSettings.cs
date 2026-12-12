using System.ComponentModel;

namespace Dentron.Orders;

internal sealed record TableSettings
{
    public required IReadOnlyList<ColumnSettings> Columns { get; init; }
    public required IReadOnlyList<(string Property, ListSortDirection Direction)> Sort { get; init; }
}
