using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace Dentron.Orders;

public partial class OrdersListView : UserControl
{
    public OrdersListView() => InitializeComponent();

    private void ClearSearch(object sender, RoutedEventArgs e) => Search.Clear();

    private void OnRowClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is not OrdersListViewModel viewModel)
            return;

        if (viewModel.SelectedOrder is null)
            return;

        if (e.OriginalSource is not DependencyObject source)
            return;

        var row = ItemsControl.ContainerFromElement(Table, source) as DataGridRow;
        if (row is null)
            return;

        if (e.ClickCount == 2 && row.Item is Data.Orders.OrderListRow order)
        {
            viewModel.OpenCardCommand?.Execute(order.OrderId);
            return;
        }

        if (viewModel.Context is not null)
            return;

        // Повторный щелчок по выделенной строке не меняет SelectedOrder.
        if (ReferenceEquals(row.Item, viewModel.SelectedOrder))
            viewModel.ShowContext();
    }

    private void CaptureDisplay(object sender, RoutedEventArgs e) => SaveDisplay();

    private void SaveDisplay()
    {
        if (DataContext is OrdersListViewModel viewModel)
            viewModel.Display = OrdersTableLayout.Capture(Table);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is not OrdersListViewModel viewModel)
            return;

        viewModel.PropertyChanging += BeforeRefresh;

        if (viewModel.Display is not null)
            OrdersTableLayout.Restore(Table, viewModel.Display);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is not OrdersListViewModel viewModel)
            return;

        viewModel.PropertyChanging -= BeforeRefresh;
        SaveDisplay();
    }

    private void BeforeRefresh(object? sender, PropertyChangingEventArgs e)
    {
        if (e.PropertyName == nameof(OrdersListViewModel.Rows))
            SaveDisplay();
    }

    private void OnRowsUpdated(object sender, DataTransferEventArgs e)
    {
        if (e.Property != ItemsControl.ItemsSourceProperty)
            return;

        if (DataContext is OrdersListViewModel viewModel && viewModel.Display is not null)
            OrdersTableLayout.RestoreSort(Table, viewModel.Display);
    }
}
