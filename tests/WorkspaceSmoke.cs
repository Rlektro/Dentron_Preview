// From the repository root in PowerShell:
// dotnet build Dentron/Dentron.csproj -c Smoke -p:CustomAfterMicrosoftCommonTargets="$PWD/tests/WorkspaceSmoke.targets"
// dotnet Dentron/bin/Smoke/net10.0-windows/Dentron.dll
using AvalonDock;
using AvalonDock.Layout;
using Dentron.Catalogs;
using Dentron.Data.Catalogs;
using Dentron.Data;
using Dentron.Data.Orders;
using Dentron.Models;
using Dentron.Orders;
using Dentron.Workspace;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Dentron;

public partial class App : Application
{
    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        Console.WriteLine("OK " + label);
    }

    private static IEnumerable<T> Find<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T match) yield return match;
            foreach (var item in Find<T>(child)) yield return item;
        }
    }

    private sealed class Factory(DbContextOptions<DentronDbContext> options) : IDbContextFactory<DentronDbContext>
    {
        public DentronDbContext CreateDbContext() => new(options);
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        DispatcherUnhandledException += (_, args) =>
        {
            Console.Error.WriteLine(args.Exception);
            args.Handled = true;
            Shutdown(1);
        };
        try
        {
            await RunAsync();
            Shutdown(0);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            Shutdown(1);
        }
    }

    private sealed class FailOnce(IOrderService service) : IOrderService
    {
        private bool fail = true;
        public Task<IReadOnlyList<OrderListRow>> GetListAsync(OrderFilter filter, CancellationToken ct = default)
        {
            if (!fail) return service.GetListAsync(filter, ct);
            fail = false;
            throw new IOException("Simulated failure");
        }
    }

    private sealed class DelayedActiveOrders(IOrderService service) : IOrderService
    {
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<IReadOnlyList<OrderListRow>> GetListAsync(OrderFilter filter, CancellationToken ct = default)
        {
            var rows = await service.GetListAsync(filter, ct);
            if (filter.State == OrderStateFilter.Active)
            {
                Started.SetResult();
                // Имитируем запоздалый ответ даже после отмены.
                await Release.Task;
            }
            return rows;
        }
    }

    private static async Task CheckStatusProtectionAsync(DentronDbContext db)
    {
        var closed = db.OrderStatuses.Where(status => status.SystemCode == OrderStatus.ClosedCode);
        try
        {
            await closed.ExecuteUpdateAsync(update => update.SetProperty(status => status.IsArchived, true));
            throw new InvalidOperationException("System status was archived");
        }
        catch (FirebirdSql.Data.FirebirdClient.FbException ex) when (ex.Message.Contains("DENTRON_SYSTEM_STATUS"))
        {
            Check(!await closed.AnyAsync(status => status.IsArchived), "cannot archive system status");
        }

        try
        {
            await closed.ExecuteDeleteAsync();
            throw new InvalidOperationException("System status was deleted");
        }
        catch (FirebirdSql.Data.FirebirdClient.FbException ex) when (ex.Message.Contains("DENTRON_SYSTEM_STATUS"))
        {
            Check(await closed.CountAsync() == 1, "cannot delete unused system status");
        }
    }

    private static async Task CheckSchemaUpgradeAsync()
    {
        var path = Path.Combine(Path.GetTempPath(), $"dentron-upgrade-{Guid.NewGuid():N}.fdb");
        var options = FirebirdConnectionSetup.CreateDbContextOptions(path, FirebirdConnectionSetup.ClientLibraryPath);
        await using var db = new DentronDbContext(options);
        await db.GetService<IMigrator>().MigrateAsync("20261211000345_FirstVersionOrderSchema");

        // Заполняем прежнюю схему без полей, добавленных в новой модели.
        await db.Database.ExecuteSqlRawAsync("""INSERT INTO "Clients" ("Name") VALUES ('Clinic')""");
        await db.Database.ExecuteSqlRawAsync("""INSERT INTO "Doctors" ("FullName") VALUES ('Doctor')""");
        await db.Database.ExecuteSqlRawAsync("""INSERT INTO "Patients" ("FullName") VALUES ('Patient')""");
        await db.Database.ExecuteSqlRawAsync("""INSERT INTO "Works" ("Name") VALUES ('Crown')""");
        await db.Database.ExecuteSqlRawAsync("""INSERT INTO "Workers" ("Name") VALUES ('Worker')""");
        await db.Database.ExecuteSqlRawAsync("""INSERT INTO "OrderStatuses" ("Name", "Color") VALUES ('Open', 'Blue')""");
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "Orders" ("Number", "ClientId", "DoctorId", "PatientId", "StatusId",
                                  "CreateDate", "OrderDate", "DueDate", "Version")
            SELECT 'OLD-01', c."Id", d."Id", p."Id", s."Id", CURRENT_DATE, CURRENT_DATE, CURRENT_TIMESTAMP, 1
            FROM "Clients" c, "Doctors" d, "Patients" p, "OrderStatuses" s
            """);
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "OrderWorks" ("OrderId", "WorkId", "ToothNumber", "Price", "Count")
            SELECT o."OrderId", w."Id", '11', 500, 1 FROM "Orders" o, "Works" w
            """);
        await db.Database.MigrateAsync();
        await OrderStatusInitializer.InitializeAsync(db);
        Check(await db.OrderStatuses.CountAsync() == 2 &&
            await db.OrderStatuses.AnyAsync(status => status.Name == "Open" && status.SystemCode == null),
            "preserve custom status when upgrading");
        Check(!db.Database.HasPendingModelChanges(), "migration snapshot matches model");
        var client = await db.Clients.SingleAsync();
        Check(!client.IsArchived && !(await db.Doctors.SingleAsync()).IsArchived &&
            !(await db.Workers.SingleAsync()).IsArchived && !(await db.Works.SingleAsync()).IsArchived,
            "existing catalog entries remain active");
        var position = await db.OrderWorks.SingleAsync();
        Check(position.ToothNumber == "11", "existing tooth number preserved");
        client.IsArchived = true;
        position.ToothNumber = null;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        Check((await db.OrderWorks.SingleAsync()).ToothNumber == null, "optional tooth number");
        var service = new EfOrderService(new Factory(options));
        var order = (await service.GetListAsync(new OrderFilter())).Single();
        Check(order.Number == "OLD-01" && order.Client == "Clinic" && order.Total == 500,
            "old order with archived client remains visible");
        position = await db.OrderWorks.SingleAsync();
        position.ToothNumber = "14-16, 21";
        client = await db.Clients.SingleAsync();
        Check(client.IsArchived, "archive flag persisted");
        client.IsArchived = false;
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        Check((await db.OrderWorks.SingleAsync()).ToothNumber == "14-16, 21" &&
            !(await db.Clients.SingleAsync()).IsArchived, "tooth range and client restoration");

        await db.GetService<IMigrator>().MigrateAsync("20261211000345_FirstVersionOrderSchema");
        await db.Database.MigrateAsync();
        db.ChangeTracker.Clear();
        await OrderStatusInitializer.InitializeAsync(db);
        Check(await db.OrderStatuses.CountAsync() == 2, "reuse closed status on reapply");
        Check(await db.OrderWorks.AsNoTracking().AnyAsync(item => item.ToothNumber == "14-16, 21"),
            "rollback and reapply migration");
        await db.Database.EnsureDeletedAsync();
    }

    private static async Task RunAsync()
    {
        await CheckSchemaUpgradeAsync();
        var path = Path.Combine(Path.GetTempPath(), $"dentron-smoke-{Guid.NewGuid():N}.fdb");
        Console.WriteLine(path);
        var options = FirebirdConnectionSetup.CreateDbContextOptions(path,
            FirebirdConnectionSetup.ClientLibraryPath);
        if (Environment.GetEnvironmentVariable("DENTRON_SMOKE_SQL") == "1")
        {
            options = new DbContextOptionsBuilder<DentronDbContext>(options)
                .LogTo(Console.WriteLine, [Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.CommandExecuted])
                .Options;
        }
        var factory = new Factory(options);
        await using (var db = factory.CreateDbContext())
        {
            await db.Database.MigrateAsync();
            await OrderStatusInitializer.InitializeAsync(db);
            await OrderStatusInitializer.InitializeAsync(db);
            await CheckStatusProtectionAsync(db);
            var statuses = await db.OrderStatuses.ToListAsync();
            var closedStatus = statuses.Single(status => status.SystemCode == OrderStatus.ClosedCode);
            Check(statuses.Count == 3 && closedStatus.IsSystem && !closedStatus.IsArchived &&
                closedStatus.Name == "Закрыт", "initial order statuses");
            var initialStatus = statuses.Single(status => status.Name == "Новый");
            var today = DateOnly.FromDateTime(DateTime.Today);
            foreach (bool closed in new[] { false, true })
            {
                var order = new Order
                {
                    OrderDate = today, CreateDate = today, DueDate = DateTime.Today,
                    Number = closed ? "B-02" : "A-01", ClosedDate = closed ? today : null,
                    StatusId = 0, PatientId = 0, DoctorId = 0, ClientId = 0,
                    Status = closed ? closedStatus : initialStatus,
                    Client = new Client { Name = "Клиника" }, Doctor = new Doctor { FullName = "Смирнов" },
                    Patient = new Patient { FullName = closed ? "Иванов" : "Петров" },
                    Discount = closed ? -10 : 10
                };
                order.Positions.Add(new OrderWork { WorkId = 0, Work = new Work { Name = "Тест" },
                    ToothNumber = "11", Price = 5000, Count = 2 });
                db.Orders.Add(order);
            }
            await db.SaveChangesAsync();
        }

        var service = new EfOrderService(factory);
        var all = await service.GetListAsync(new OrderFilter());
        Check(all.Count == 2 && all[0].Number == "B-02", "default filter and order");
        var active = await service.GetListAsync(new OrderFilter
        {
            State = OrderStateFilter.Active,
            Search = "пЕТр"
        });
        Check(active.Single().Total == 9000, "active, Cyrillic search and discount");
        var row = active.Single();
        Check(row.Client == "Клиника" && row.Doctor == "Смирнов" && row.Patient == "Петров",
            "client, doctor and patient mapped to the correct fields");
        var closedRows = await service.GetListAsync(new OrderFilter
        {
            State = OrderStateFilter.Closed,
            Search = "b-0"
        });
        Check(closedRows.Single().Total == 11000, "closed, number search and surcharge");
        var delayed = new DelayedActiveOrders(service);
        var list = new OrdersListViewModel(delayed);
        var command = list.ApplyStateFilterCommand;
        var firstLoad = command.ExecuteAsync(OrderStateFilter.Active);
        await delayed.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Check(command.CanExecute(OrderStateFilter.Closed), "filter available while loading");
        await command.ExecuteAsync(OrderStateFilter.Closed);
        delayed.Release.SetResult();
        await firstLoad;
        Check(list.IsClosed && list.Rows.Single().ClosedDate.HasValue && !list.IsLoading &&
            list.ErrorMessage == null, "late response cannot replace latest filter results");
        var retry = new OrdersListViewModel(new FailOnce(service));
        await retry.LoadAsync();
        Check(retry.HasError && !retry.IsEmpty && !retry.IsLoading, "load failure");
        await retry.LoadCommand.ExecuteAsync(null);
        Check(retry.Rows.Count == 2 && retry.ErrorMessage == null, "retry");
        var workspace = new WorkspaceViewModel(() => new OrdersListViewModel(service), new EfCatalogs(factory), new EfOrders(factory));
        var window = new MainWindow(new MainViewModel(workspace));
        window.Show();
        await workspace.OpenOrdersCommand.ExecuteAsync(null);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var source = workspace.ActiveOrders!;
        Check(source.Rows.Count == 2, "orders loaded");
        var table = Find<DataGrid>(window).First();
        Check(table.IsReadOnly && table.SelectionMode == DataGridSelectionMode.Single, "read-only table");
        var activeButton = Find<RadioButton>(window).Single(button => Equals(button.Content, "Активные"));
        Check(activeButton.Command == source.ApplyStateFilterCommand, "filter binding");
        source.SearchText = "missing-999";
        await source.LoadAsync();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(source.IsEmpty && Find<TextBlock>(window).Any(text => text.IsVisible &&
            text.Text == "Наряды не найдены"), "empty search result");
        source.SearchText = string.Empty;
        await source.LoadAsync();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(!source.IsEmpty && !source.HasError && table.Items.Count == 2, "rows restored");
        table.SelectedIndex = 0;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(Find<OrderContextView>(window).Count(v => v.IsVisible) == 1, "one context panel");
        Check(Find<TextBlock>(window).Any(t => t.Text == "Наряд № B-02"), "selected number");
        source.Context!.DismissCommand.Execute(null);
        Check(source.SelectedOrder != null && source.Context == null, "dismiss preserves selection");
        var selectedRow = Find<DataGridRow>(table).First(row => row.IsSelected);
        selectedRow.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
            System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
        {
            RoutedEvent = System.Windows.Input.Mouse.PreviewMouseDownEvent
        });
        Check(source.Context != null, "click selected row to reopen context");
        var manager = Find<DockingManager>(window).Single();
        var first = (LayoutDocument)manager.Layout.ActiveContent;
        table.Columns[0].Width = new DataGridLength(142);
        table.Columns[0].DisplayIndex = 2;
        table.Items.SortDescriptions.Add(new System.ComponentModel.SortDescription("Number",
            System.ComponentModel.ListSortDirection.Ascending));
        var duplicate = Find<Button>(window).Single(b => Equals(b.Content, "Дублировать"));
        duplicate.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await source.DuplicateCommand!.ExecuteAsync(null);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var copy = workspace.ActiveOrders!;
        Check(copy != source && copy.SelectedOrder == null && copy.Rows.Count == 2, "independent copy");
        var pane = (LayoutDocumentPane)first.Parent;
        Check(pane.Children[1].Content == workspace.ActiveDocument, "copy placement");
        Check(!Find<OrderContextView>(window).Any(v => v.IsVisible), "no selection in copy");
        var copyTable = Find<DataGrid>(window).First(g => g.DataContext == copy);
        Check(copyTable.Columns[0].Width.Value == 142 && copyTable.Items.SortDescriptions.Count == 1,
            "column width and sorting");
        Check(copyTable.Columns[0].DisplayIndex == 2 && copyTable.Columns[2].Width.IsStar,
            "column order and proportional width");
        var second = new LayoutDocumentPane();
        ((LayoutPanel)pane.Parent).Children.Add(second);
        var copiedDocument = pane.Children[1];
        pane.Children.Remove(copiedDocument);
        second.Children.Add(copiedDocument);
        copiedDocument.IsActive = true;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        copy.SelectedOrder = copy.Rows[1];
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(Find<TextBlock>(window).Any(t => t.Text == "Наряд № A-01"), "second group selection");
        first.IsActive = true;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(Find<TextBlock>(window).Any(t => t.Text == "Наряд № B-02"), "first group selection restored");
        copiedDocument.IsActive = true;
        await copy.DuplicateCommand!.ExecuteAsync(null);
        Check(second.Children.Count == 2 && second.Children[1].Content == workspace.ActiveDocument,
            "duplicate in second group");
        ((LayoutDocument)second.Children[1]).Close();
        copy.SearchText = "Петров";
        copy.SearchText = "Иванов";
        await copy.LoadAsync();
        Check(copy.Rows.Single().Number == "B-02" && copy.SelectedOrder == null && source.Rows.Count == 2, "independent filter");
        first.Float();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(first.IsFloating && workspace.Documents.Count == 2, "float table");
        first.Dock();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(!first.IsFloating && workspace.Documents.Any(d => d.Content == source), "dock same table");
        first.Close();
        await workspace.OpenOrdersCommand.ExecuteAsync(null);
        Check(workspace.Documents.Count == 2 && workspace.ActiveOrders != source, "close and reopen");
        foreach (var kind in Enum.GetValues<CatalogKind>())
        {
            await workspace.OpenCatalogCommand.ExecuteAsync(kind);
            var catalog = (CatalogsViewModel)workspace.ActiveDocument!.Content;
            catalog.AddCommand.Execute(null);
            catalog.Name = "Тест справочника";
            catalog.Amount = "12,50";
            await catalog.SaveCommand.ExecuteAsync(null);
            Check(catalog.Selected?.Name == "Тест справочника", $"save {kind}");
            await workspace.OpenCatalogCommand.ExecuteAsync(kind);
            Check(workspace.ActiveDocument.Content == catalog, $"reuse {kind}");
        }
        await using (var setup = factory.CreateDbContext())
            await EfOrders.InitializeSettingsAsync(setup);

        await workspace.NewOrderCommand.ExecuteAsync(null);
        var card = (OrderCardViewModel)workspace.ActiveDocument!.Content;
        await card.SaveCommand.ExecuteAsync(null);
        Check(card.OrderId == null && card.Error != null, "required order fields");

        await using (var db = factory.CreateDbContext())
        {
            var orders = new EfOrders(factory);
            var work = await db.Works.FirstAsync();
            var input = new NewOrder
            {
                DraftId = Guid.NewGuid(),
                ClientId = (await db.Clients.FirstAsync()).Id,
                DoctorId = (await db.Doctors.FirstAsync()).Id,
                PatientId = (await db.Patients.FirstAsync()).Id,
                DueDate = DateTime.Today.AddDays(3),
                Discount = -10,
                Positions = [new WorkEntry(work.Id, null, 2, 500)]
            };
            var created = await orders.CreateAsync(input);
            Check(created == await orders.CreateAsync(input), "same draft saved once");
            var edited = input with { DraftId = Guid.NewGuid(), Discount = 5,
                Positions = [new WorkEntry(work.Id, "21", 3, 250)] };
            var updated = await orders.UpdateAsync(created.OrderId, created.Version, edited);
            var details = await orders.ReadAsync(created.OrderId);
            Check(updated.Number == created.Number && details.Version == 2 &&
                details.Discount == 5 && details.Positions.Single() == edited.Positions.Single(),
                "update preserves number and replaces positions");
            try
            {
                await orders.UpdateAsync(created.OrderId, 1, edited with { DraftId = Guid.NewGuid() });
                throw new InvalidOperationException("Stale order accepted");
            }
            catch (DbUpdateConcurrencyException)
            {
                Check((await orders.ReadAsync(created.OrderId)).Version == 2, "reject stale version");
            }
            Check(await db.OrderHistory.AnyAsync(change => change.OrderId == created.OrderId &&
                change.Version == 1 && change.DraftId == input.DraftId), "first order revision");
            var settings = await db.LabSettings.SingleAsync();
            settings.OrderNumberingMode = OrderNumberingMode.PerClient;
            await db.SaveChangesAsync();
            var next = await orders.CreateAsync(input with { DraftId = Guid.NewGuid() });
            Check(next.Number != created.Number, "client numbering preserves earlier number");
        }
        window.Close();
        await using var cleanup = factory.CreateDbContext();
        await cleanup.Database.EnsureDeletedAsync();
    }
}
