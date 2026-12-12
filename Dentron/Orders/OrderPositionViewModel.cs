using CommunityToolkit.Mvvm.ComponentModel;
using Dentron.Data.Catalogs;
using Dentron.Data.Orders;

namespace Dentron.Orders;

internal partial class OrderPositionViewModel : ObservableObject
{
    private readonly Action _recalculate;
    public CatalogRow Work { get; }

    public OrderPositionViewModel(CatalogRow work, decimal? initialPrice, Action recalculate)
    {
        Work = work;
        _recalculate = recalculate;
        Price = initialPrice?.ToString("0.00") ?? string.Empty;
    }

    [ObservableProperty] private string toothNumber = string.Empty;
    [ObservableProperty] private string count = "1";
    [ObservableProperty] private string price = string.Empty;

    private int Quantity => int.TryParse(Count, out var quantity) ? quantity : 0;
    private decimal? UnitPrice => OrderCardViewModel.ReadAmount(Price);
    public decimal? Subtotal => Quantity > 0 && UnitPrice >= 0 ? Quantity * UnitPrice : null;

    partial void OnPriceChanged(string value) => Update();
    partial void OnCountChanged(string value) => Update();

    private void Update()
    {
        OnPropertyChanged(nameof(Subtotal));
        _recalculate();
    }

    public WorkEntry ToEntry() => new(Work.Id,
        string.IsNullOrWhiteSpace(ToothNumber) ? null : ToothNumber.Trim(), Quantity, UnitPrice!.Value);
}
