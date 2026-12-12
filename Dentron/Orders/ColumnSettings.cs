using System.ComponentModel;

namespace Dentron.Orders;

internal sealed record ColumnSettings
{
    public required int DisplayIndex { get; init; }
    public required double Width { get; init; }
    public required bool IsStar { get; init; }
    public ListSortDirection? SortDirection { get; init; }
}
