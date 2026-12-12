using CommunityToolkit.Mvvm.Input;
using Dentron.Data.Orders;

namespace Dentron.Orders;

internal partial class OrderContextViewModel(
    OrderListRow order,
    IAsyncRelayCommand<int>? openCard,
    IAsyncRelayCommand<int>? closeOrder,
    Action dismiss)
{
    public OrderListRow Order { get; } = order;
    public IAsyncRelayCommand<int>? OpenCardCommand { get; } = openCard;
    public IAsyncRelayCommand<int>? CloseOrderCommand { get; } = closeOrder;
    public string OpenLabel => Order.ClosedDate.HasValue ? "Просмотреть" : "Изменить";
    public bool CanClose => !Order.ClosedDate.HasValue;

    [RelayCommand]
    private void Dismiss() => dismiss();

    [RelayCommand]
    private async Task CloseAsync()
    {
        if (CloseOrderCommand?.CanExecute(Order.OrderId) == true)
            await CloseOrderCommand.ExecuteAsync(Order.OrderId);
    }
}
