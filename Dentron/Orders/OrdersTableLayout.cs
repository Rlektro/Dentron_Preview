using System.ComponentModel;
using System.Windows.Controls;

namespace Dentron.Orders;

internal static class OrdersTableLayout
{
    public static TableSettings Capture(DataGrid table)
    {
        return new TableSettings
        {
            Columns = table.Columns.Select(column => new ColumnSettings
            {
                DisplayIndex = column.DisplayIndex,
                Width = column.Width.Value,
                IsStar = column.Width.IsStar,
                SortDirection = column.SortDirection
            }).ToArray(),

            Sort = table.Items.SortDescriptions
                .Select(sort => (sort.PropertyName, sort.Direction))
                .ToArray()
        };
    }

    public static void Restore(DataGrid table, TableSettings settings)
    {
        // Привязываем настройки к исходным столбцам до восстановления их порядка.
        var columns = table.Columns.Zip(settings.Columns, (column, layout) => (column, layout));
        foreach (var (column, layout) in columns.OrderBy(pair => pair.layout.DisplayIndex))
        {
            column.DisplayIndex = layout.DisplayIndex;
            var unit = layout.IsStar ? DataGridLengthUnitType.Star : DataGridLengthUnitType.Pixel;
            column.Width = new DataGridLength(layout.Width, unit);
        }

        RestoreSort(table, settings);
    }

    public static void RestoreSort(DataGrid table, TableSettings settings)
    {
        using (table.Items.DeferRefresh())
        {
            table.Items.SortDescriptions.Clear();
            foreach (var (property, direction) in settings.Sort)
                table.Items.SortDescriptions.Add(new SortDescription(property, direction));
        }

        foreach (var (column, layout) in table.Columns.Zip(settings.Columns))
            column.SortDirection = layout.SortDirection;
    }
}
