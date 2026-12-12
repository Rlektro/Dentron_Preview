using Dentron.Data.Catalogs;
using Dentron.Data;
using Dentron.Data.Orders;
using Dentron.Orders;
using Dentron.Workspace;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Configuration;
using System.Data;
using System.IO;
using System.Windows;
namespace Dentron
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private ServiceProvider? _serviceProvider;
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            AppTheme.Restore();

            var services = new ServiceCollection();
            bool demo = e.Args.Contains("--demo");
            var databasePath = demo ? DemoData.Path : FirebirdConnectionSetup.DatabasePath;
            var connerctionString = FirebirdConnectionSetup.CreateConnectionString(databasePath, FirebirdConnectionSetup.ClientLibraryPath);
            services.AddDbContextFactory<DentronDbContext>(option => option.UseFirebird(connerctionString));
            services.AddTransient<IOrders, EfOrders>();
            services.AddTransient<IOrderService>(provider => provider.GetRequiredService<IOrders>());


            services.AddTransient<OrdersListViewModel>();

            services.AddTransient<Func<OrdersListViewModel>>(provider =>
                () => provider.GetRequiredService<OrdersListViewModel>());

            services.AddTransient<WorkspaceViewModel>();
            services.AddTransient<StockService>();
            services.AddTransient<ICatalogs, EfCatalogs>();

            services.AddTransient<MainViewModel>();
            services.AddSingleton<MainWindow>(provider =>
                            new MainWindow(provider.GetRequiredService<MainViewModel>()));

            _serviceProvider = services.BuildServiceProvider();
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

                var factory = _serviceProvider.GetRequiredService<IDbContextFactory<DentronDbContext>>();
                await using var db = await factory.CreateDbContextAsync();
                await db.Database.MigrateAsync();
                await OrderStatusInitializer.InitializeAsync(db);
                await EfOrders.InitializeSettingsAsync(db);
                if (demo)
                    await DemoData.FillAsync(db, _serviceProvider.GetRequiredService<IOrders>());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось подготовить базу Dentron.\n\n{databasePath}\n\n{ex.Message}",
                "Ошибка запуска Dentron",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
                Shutdown(1);
                return;
            }
            MainWindow window = _serviceProvider.GetRequiredService<MainWindow>();
            window.Show();
            if (window.DataContext is MainViewModel main)
            {
                await main.Workspace.OpenOrdersCommand.ExecuteAsync(null);
            }
        }
        protected override void OnExit(ExitEventArgs e)
        {
            _serviceProvider?.Dispose();
            base.OnExit(e);
        }
    }

}
