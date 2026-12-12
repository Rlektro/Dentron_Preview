using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dentron.Data.Orders;

namespace Dentron.Orders;

internal partial class OrdersListViewModel : ObservableObject
{
    private const int SearchDelayMilliseconds = 300;

    private readonly IOrderService _orderService;
    private CancellationTokenSource? _loadCancellation;
    private bool _isInitialized;

    public OrdersListViewModel(IOrderService orderService)
    {
        _orderService = orderService;
    }

    public TableSettings? Display { get; set; }
    public IAsyncRelayCommand? DuplicateCommand { get; set; }
    public IAsyncRelayCommand<int>? OpenCardCommand { get; set; }
    public IAsyncRelayCommand<int>? CloseOrderCommand { get; set; }
    public string? SourceKey { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private IReadOnlyList<OrderListRow> rows = [];

    [ObservableProperty]
    private OrderListRow? selectedOrder;

    [ObservableProperty]
    private OrderContextViewModel? context;

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private string? errorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool isLoading;

    public bool HasError => ErrorMessage is not null;
    public bool IsEmpty => !IsLoading && !HasError && Rows.Count == 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAll))]
    [NotifyPropertyChangedFor(nameof(IsActive))]
    [NotifyPropertyChangedFor(nameof(IsClosed))]
    private OrderStateFilter state = OrderStateFilter.All;

    public bool IsAll => State == OrderStateFilter.All;
    public bool IsActive => State == OrderStateFilter.Active;
    public bool IsClosed => State == OrderStateFilter.Closed;

    partial void OnSelectedOrderChanged(OrderListRow? value) => ShowContext();

    [RelayCommand]
    private void ToggleContext()
    {
        if (Context is null)
            ShowContext();
        else
            Context = null;
    }

    public void ShowContext()
    {
        Context = SelectedOrder is null ? null :
            new OrderContextViewModel(SelectedOrder, OpenCardCommand, CloseOrderCommand, () => Context = null);
    }

    public void ShowError(string message) => ErrorMessage = message;

    public void CopyFrom(OrdersListViewModel source)
    {
        State = source.State;
        SearchText = source.SearchText;
        Display = source.Display;
    }

    partial void OnSearchTextChanged(string value)
    {
        if (_isInitialized)
            _ = RefreshAsync(debounce: true);
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ApplyStateFilterAsync(OrderStateFilter value)
    {
        if (State == value)
            return;

        State = value;
        await LoadAsync();
    }

    [RelayCommand]
    public Task LoadAsync()
    {
        _isInitialized = true;
        return RefreshAsync(debounce: false);
    }

    public void Cancel() => _loadCancellation?.Cancel();

    private async Task RefreshAsync(bool debounce)
    {
        Cancel();

        using var request = new CancellationTokenSource();
        _loadCancellation = request;
        var token = request.Token;

        var filter = new OrderFilter
        {
            State = State,
            Search = SearchText
        };
        IsLoading = true;
        ErrorMessage = null;

        try
        {
            if (debounce)
                await Task.Delay(SearchDelayMilliseconds, token);

            var result = await Task.Run(
                () => _orderService.GetListAsync(filter, token), token);

            if (token.IsCancellationRequested)
                return;

            UpdateRows(result);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Поиск отменён при новом запросе или закрытии вкладки.
        }
        catch (Exception exception)
        {
            if (!token.IsCancellationRequested)
                HandleLoadError(exception);
        }
        finally
        {
            if (_loadCancellation == request)
            {
                _loadCancellation = null;
                IsLoading = false;
            }
        }
    }

    private void UpdateRows(IReadOnlyList<OrderListRow> newRows)
    {
        var selectedOrderId = SelectedOrder?.OrderId;
        bool wasContextVisible = Context is not null;

        Rows = newRows;

        if (selectedOrderId.HasValue)
            SelectedOrder = Rows.FirstOrDefault(order => order.OrderId == selectedOrderId.Value);
        else
            SelectedOrder = null;

        if (!wasContextVisible)
            Context = null;
    }

    private void HandleLoadError(Exception exception)
    {
        System.Diagnostics.Trace.TraceError(exception.ToString());

        SelectedOrder = null;
        Rows = [];
        ErrorMessage = "Не удалось загрузить наряды. Повторите запрос.";
    }
}
