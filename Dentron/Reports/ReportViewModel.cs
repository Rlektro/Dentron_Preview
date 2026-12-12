using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dentron.Data.Orders;

namespace Dentron.Reports;

internal record ClientSummary(string Client, int Count, int Active, int Closed, decimal Total);

internal partial class ReportViewModel(IOrders orders) : ObservableObject
{
    [ObservableProperty] private DateTime? fromDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
    [ObservableProperty] private DateTime? toDate = DateTime.Today;
    [ObservableProperty] private ClientSummary[] rows = [];
    [ObservableProperty] private string summary = "";

    [RelayCommand]
    public async Task LoadAsync()
    {
        Rows = [];
        if (FromDate is not DateTime start || ToDate is not DateTime end || start > end)
        {
            Summary = "Проверьте даты периода.";
            return;
        }
        Summary = "Формирование отчёта…";
        try
        {
            var all = await orders.GetListAsync(new OrderFilter());
            Rows = all.Where(order => order.OrderDate >= DateOnly.FromDateTime(start) && order.OrderDate <= DateOnly.FromDateTime(end))
                .GroupBy(order => new { order.ClientId, order.Client })
                .Select(group => new ClientSummary(group.Key.Client, group.Count(),
                    group.Count(order => !order.ClosedDate.HasValue), group.Count(order => order.ClosedDate.HasValue),
                    group.Sum(order => order.Total))).OrderByDescending(row => row.Total).ToArray();
            Summary = $"{start:dd.MM.yyyy} – {end:dd.MM.yyyy}   ·   Нарядов: {Rows.Sum(row => row.Count)}   ·   Закрыто: {Rows.Sum(row => row.Closed)}   ·   Стоимость: {Rows.Sum(row => row.Total):N2} ₽";
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError(ex.ToString());
            Summary = "Не удалось сформировать отчёт. Повторите запрос.";
        }
    }
}
