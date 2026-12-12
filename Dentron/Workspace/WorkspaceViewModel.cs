using Dentron.Catalogs;
using Dentron.Data;
using Dentron.Warehouse;
using Dentron.Reports;
using Dentron.Data.Catalogs;
using Dentron.Data.Orders;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dentron.Orders;
using System.Collections.ObjectModel;

namespace Dentron.Workspace
{
    internal partial class WorkspaceViewModel : ObservableObject
    {
        private int copyNumber;
        private readonly ICatalogs _catalogs;
        private readonly IOrders _orders;
        private readonly StockService _stock;
        private readonly Func<OrdersListViewModel> _createOrdersList;

        public WorkspaceViewModel(
            Func<OrdersListViewModel> createOrdersList, ICatalogs catalogs, IOrders orders, StockService stock)
        {
            _createOrdersList = createOrdersList;
            _catalogs = catalogs;
            _orders = orders;
            _stock = stock;
        }

        public ObservableCollection<WorkspaceDocument> Documents { get; } = [];

        [RelayCommand]
        private Task OpenStockAsync() => OpenOrActivateAsync("warehouse/stock", "Склад",
            () => new StockViewModel(_stock), view => view.LoadAsync());

        [RelayCommand]
        private Task OpenReportAsync() => OpenOrActivateAsync("reports/clients", "Наряды по заказчикам",
            () => new ReportViewModel(_orders), view => view.LoadAsync());

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ActiveOrders))]
        private WorkspaceDocument? activeDocument;

        public OrdersListViewModel? ActiveOrders => ActiveDocument?.Content as OrdersListViewModel;

        private OrdersListViewModel CreateList()
        {
            var list = _createOrdersList();
            list.OpenCardCommand = new AsyncRelayCommand<int>(OpenCardAsync, AsyncRelayCommandOptions.AllowConcurrentExecutions);
            list.CloseOrderCommand = new AsyncRelayCommand<int>(id => CloseOrderAsync(list, id), AsyncRelayCommandOptions.AllowConcurrentExecutions);
            list.DuplicateCommand = new AsyncRelayCommand(() => DuplicateAsync(list));
            return list;
        }

        private Task DuplicateAsync(OrdersListViewModel source)
        {
            var original = Documents.First(d => d.Content == source);
            var copy = CreateList();
            copy.CopyFrom(source);
            copy.SourceKey = original.Key;
            return OpenOrActivateAsync($"orders/copy/{Guid.NewGuid():N}",
                $"Наряды · копия {++copyNumber}", () => copy, list => list.LoadAsync());
        }

        private async Task OpenOrActivateAsync<TViewModel>(string key,
            string title,
            Func<TViewModel> createViewModel,
            Func<TViewModel, Task>? loadAsync = null)
            where TViewModel : class
        {
            var existing = Documents.FirstOrDefault(
                document => document.Key == key);

            if (existing is not null)
            {
                ActiveDocument = existing;
                return;
            }

            var viewModel = createViewModel();

            var document = new WorkspaceDocument(
                key,
                title,
                viewModel);

            Documents.Add(document);

            ActiveDocument = document;

            if (loadAsync is not null)
            {
                await loadAsync(viewModel);
            }
        }

        [RelayCommand]
        private Task OpenOrdersAsync()
        {
            return OpenOrActivateAsync(
                WorkspaceDocumentKeys.AllOrders,
                "Наряды",
                CreateList,
                viewModel => viewModel.LoadAsync());
        }

        [RelayCommand(AllowConcurrentExecutions = true)]
        private Task OpenCatalogAsync(CatalogKind kind)
        {
            var title = kind switch
            {
                CatalogKind.Clients => "Клиенты",
                CatalogKind.Doctors => "Врачи",
                CatalogKind.Patients => "Пациенты",
                CatalogKind.Workers => "Техники",
                CatalogKind.Works => "Работы",
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            };

            return OpenOrActivateAsync($"catalogs/{kind.ToString().ToLowerInvariant()}", title,
                () => new CatalogsViewModel(kind, _catalogs, RefreshOrderListsAsync),
                catalog => catalog.LoadAsync());
        }

        private readonly HashSet<int> _closingOrders = [];

        private Task OpenCardAsync(int id)
        {
            if (_closingOrders.Contains(id)) return Task.CompletedTask;
            var existing = Documents.FirstOrDefault(document =>
                document.Content is OrderCardViewModel card && card.OrderId == id);
            if (existing is not null)
            {
                ActiveDocument = existing;
                return Task.CompletedTask;
            }

            var key = WorkspaceDocumentKeys.OrderCard(id);
            var card = CreateCard(key);
            return OpenOrActivateAsync(key, "Наряд", () => card, item => item.OpenAsync(id));
        }

        private async Task CloseOrderAsync(OrdersListViewModel source, int id)
        {
            if (source.SelectedOrder is not { } row || row.OrderId != id || !_closingOrders.Add(id))
                return;

            var card = Documents.Select(document => document.Content).OfType<OrderCardViewModel>()
                .FirstOrDefault(item => item.OrderId == id);
            bool locked = false;
            bool closed = false;
            try
            {
                if (card is not null)
                {
                    locked = card.TryBeginClose(row.Version);
                    if (!locked)
                    {
                        source.ShowError("Проверьте открытую карточку. Сохраните изменения и обновите таблицу перед закрытием.");
                        return;
                    }
                }
                await _orders.CloseAsync(id, row.Version);
                closed = true;
                if (card is not null)
                    await card.OpenAsync(id);
                await RefreshOrderListsAsync();
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
            {
                source.ShowError("Наряд уже изменён в другой вкладке или сеансе. Обновите таблицу и повторите действие.");
            }
            catch (Exception exception)
            {
                System.Diagnostics.Trace.TraceError(exception.ToString());
                source.ShowError("Не удалось закрыть наряд. Обновите таблицу и попробуйте ещё раз.");
            }
            finally
            {
                if (locked && !closed) card?.CancelClose();
                _closingOrders.Remove(id);
            }
        }

        private OrderCardViewModel CreateCard(string key)
        {
            return new OrderCardViewModel(_orders, _catalogs, async saved =>
            {
                var current = Documents.FirstOrDefault(item => item.Key == key);
                if (current is not null)
                    current.Title = $"Наряд № {saved.Number}";
                await RefreshOrderListsAsync();
            });
        }

        [RelayCommand]
        private async Task NewOrderAsync()
        {
            var key = $"orders/new/{Guid.NewGuid():N}";
            var card = CreateCard(key);
            await OpenOrActivateAsync(key, "Новый наряд", () => card, item => item.LoadAsync());
        }

        private Task RefreshOrderListsAsync()
        {
            var tables = Documents.Select(document => document.Content).OfType<OrdersListViewModel>();
            return Task.WhenAll(tables.Select(table => table.LoadAsync()));
        }

        public void OnDocumentClosed(WorkspaceDocument document)
        {
            if (document.Content is OrdersListViewModel list) list.Cancel();
            Documents.Remove(document);
            if (ActiveDocument == document) ActiveDocument = null;
        }
    }
}
