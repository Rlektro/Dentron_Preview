using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dentron.Data;
using Dentron.Models;
using System.Globalization;

namespace Dentron.Warehouse;

internal partial class StockViewModel(StockService service) : ObservableObject
{
    private StockData _data = new([], [], []);
    public StockRow[] Rows => _data.Rows;
    public IEnumerable<MaterialMovement> History => _data.History.Where(item => item.MaterialId == Selected?.Id);
    [ObservableProperty] private Batch[] batches = [];
    [ObservableProperty] private StockRow? selected;
    [ObservableProperty] private Batch? batch;
    [ObservableProperty] private string name = "";
    [ObservableProperty] private string unit = "шт";
    [ObservableProperty] private string quantity = "";
    [ObservableProperty] private string price = "";
    [ObservableProperty] private string invoice = "";
    [ObservableProperty] private string supplier = "";
    [ObservableProperty] private string reason = "";
    [ObservableProperty] private DateTime? date = DateTime.Today;
    [ObservableProperty] private bool issue;
    [ObservableProperty] private bool allowNegative;
    [ObservableProperty] private string? error;
    [ObservableProperty] private bool ready = true;

    partial void OnSelectedChanged(StockRow? value)
    {
        AllowNegative = false;
        OnPropertyChanged(nameof(History));
        Batches = [new(0, "Автоматически (FIFO)", 0), .. (value == null ? Array.Empty<Batch>() : _data.Batches[value.Id])];
        Batch = Batches[0];
    }

    partial void OnQuantityChanged(string value) => AllowNegative = false;
    partial void OnIssueChanged(bool value) => AllowNegative = false;

    [RelayCommand]
    public Task LoadAsync() => ExecuteAsync(null);

    [RelayCommand]
    private Task AddAsync() => ExecuteAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(Name) || string.IsNullOrWhiteSpace(Unit))
            throw new InvalidOperationException("Укажите название и единицу измерения.");
        await service.AddAsync(Name.Trim(), Unit.Trim());
    }, adding: true);

    private static decimal Amount(string text, int scale)
    {
        if (!decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var value) || value >= 1000000000000000m || decimal.Round(value, scale) != value)
            throw new InvalidOperationException($"Введите число с точностью до {scale} знаков после запятой.");
        return value;
    }

    [RelayCommand]
    private Task PostAsync() => ExecuteAsync(async () =>
    {
        if (Selected == null || Date == null) throw new InvalidOperationException("Выберите материал и дату.");
        decimal count = Amount(Quantity, 3);
        if (count <= 0) throw new InvalidOperationException("Количество должно быть больше нуля.");
        if (Issue && string.IsNullOrWhiteSpace(Reason)) throw new InvalidOperationException("Укажите причину списания.");
        if (!Issue && (string.IsNullOrWhiteSpace(Supplier) || string.IsNullOrWhiteSpace(Invoice)))
            throw new InvalidOperationException("Укажите поставщика и номер накладной.");
        await service.PostAsync(new MaterialMovement
        {
            MaterialId = Selected.Id, MovementDate = DateOnly.FromDateTime(Date.Value),
            Quantity = Issue ? -count : count, Price = Issue ? null : Amount(Price, 2),
            Supplier = Issue ? null : Supplier.Trim(), Invoice = Issue ? null : Invoice.Trim(),
            Reason = Issue ? Reason.Trim() : null
        }, Batch?.Id > 0 ? Batch.Id : null, AllowNegative);
        Quantity = Price = Reason = "";
    });

    private async Task ExecuteAsync(Func<Task>? action, bool adding = false)
    {
        if (!Ready) return;
        Ready = false;
        Error = null;
        bool saved = false;
        try
        {
            int? id = Selected?.Id;
            if (action != null)
            {
                await action();
                saved = true;
            }
            _data = await service.ReadAsync();
            Selected = null;
            OnPropertyChanged(nameof(Rows));
            Selected = _data.Rows.FirstOrDefault(row => row.Name == Name.Trim() && row.Unit == Unit.Trim() && adding)
                ?? _data.Rows.FirstOrDefault(row => row.Id == id) ?? Rows.FirstOrDefault();
            if (adding) Name = "";
            OnPropertyChanged(nameof(History));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError(ex.ToString());
            Error = saved ? "Записано. Обновите остатки." : ex is InvalidOperationException ? ex.Message :
                "Не удалось выполнить действие. Проверьте данные и уникальность материала.";
        }
        finally { Ready = true; }
    }
}
