using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dentron.Data.Catalogs;
using System.Globalization;

namespace Dentron.Catalogs;

internal partial class CatalogsViewModel : ObservableObject
{
    private readonly ICatalogs _catalogs;
    private readonly Func<Task> _refreshOrders;
    private IReadOnlyList<CatalogRow> _items = [];
    private int _editingId;

    public CatalogsViewModel(CatalogKind kind, ICatalogs catalogs, Func<Task> refreshOrders)
    {
        Kind = kind;
        _catalogs = catalogs;
        _refreshOrders = refreshOrders;
    }

    public CatalogKind Kind { get; }
    public bool CanArchive => Kind != CatalogKind.Patients;
    public bool IsWork => Kind == CatalogKind.Works;
    public bool HasAmount => IsWork || Kind == CatalogKind.Clients;
    public string AmountLabel => IsWork ? "Базовая цена, ₽" : "Скидка, %";
    public string NameLabel => Kind is CatalogKind.Clients or CatalogKind.Works ? "Название" : "ФИО";
    public string ArchiveLabel => ShowArchived ? "Восстановить" : "В архив";
    public string EditorTitle => _editingId == 0 ? "Новая запись" : "Редактирование";
    public bool CanBrowse => !IsEditing && !IsBusy;

    [ObservableProperty]
    private IReadOnlyList<CatalogRow> rows = [];

    [ObservableProperty]
    private CatalogRow? selected;

    [ObservableProperty]
    private string search = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ArchiveLabel))]
    private bool showArchived;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBrowse))]
    private bool isEditing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBrowse))]
    private bool isBusy;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string amount = string.Empty;

    [ObservableProperty]
    private string tag = string.Empty;

    [ObservableProperty]
    private string? error;

    partial void OnSearchChanged(string value) => Filter();
    partial void OnShowArchivedChanged(bool value) => Filter();

    private void Filter()
    {
        var text = Search.Trim();
        Rows = _items.Where(item => item.IsArchived == ShowArchived &&
            (item.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase) ||
             item.Tag?.Contains(text, StringComparison.CurrentCultureIgnoreCase) == true)).ToArray();
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        IsBusy = true;
        Error = null;
        try
        {
            _items = await _catalogs.GetRowsAsync(Kind);
            Filter();
        }
        catch (Exception exception)
        {
            Report(exception, "Не удалось обновить список. Нажмите «Обновить».");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Add() => StartEditing(null);

    [RelayCommand]
    private void Edit()
    {
        if (Selected is not null)
            StartEditing(Selected);
    }

    private void StartEditing(CatalogRow? row)
    {
        _editingId = row?.Id ?? 0;
        OnPropertyChanged(nameof(EditorTitle));
        Name = row?.Name ?? string.Empty;
        Amount = (row?.Price ?? row?.DefaultDiscount)?.ToString("0.##") ?? string.Empty;
        Tag = row?.Tag ?? string.Empty;
        Error = null;
        IsEditing = true;
    }

    [RelayCommand]
    private void Cancel()
    {
        IsEditing = false;
        Error = null;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            Error = $"Заполните поле «{NameLabel}».";
            return;
        }

        decimal? amount = null;
        if (HasAmount && !string.IsNullOrWhiteSpace(Amount))
        {
            if (!decimal.TryParse(Amount.Trim().Replace(',', '.'), NumberStyles.AllowLeadingSign |
                NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) ||
                decimal.Round(value, 2) != value)
            {
                Error = "Введите число с точностью до двух знаков после запятой.";
                return;
            }

            if (IsWork && value < 0)
            {
                Error = "Цена не может быть отрицательной.";
                return;
            }
            amount = value;
        }

        var row = new CatalogRow
        {
            Id = _editingId,
            Name = Name.Trim(),
            Price = IsWork ? amount : null,
            DefaultDiscount = Kind == CatalogKind.Clients ? amount : null,
            Tag = string.IsNullOrWhiteSpace(Tag) ? null : Tag.Trim()
        };

        IsBusy = true;
        try
        {
            int id = await _catalogs.SaveAsync(Kind, row);
            IsEditing = false;
            ShowArchived = false;
            Search = string.Empty;
            await LoadAsync();
            Selected = Rows.FirstOrDefault(item => item.Id == id);
            if (row.Id != 0 && Kind is CatalogKind.Clients or CatalogKind.Doctors or CatalogKind.Patients)
                await _refreshOrders();
        }
        catch (Exception exception)
        {
            Report(exception, IsEditing ? "Не удалось сохранить запись." : "Запись сохранена. Обновите список.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ToggleArchiveAsync()
    {
        if (!CanArchive || Selected is null)
            return;

        IsBusy = true;
        try
        {
            await _catalogs.SetArchivedAsync(Kind, Selected.Id, !Selected.IsArchived);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            Report(exception, "Не удалось изменить состояние записи.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Report(Exception exception, string message)
    {
        System.Diagnostics.Trace.TraceError(exception.ToString());
        Error = message;
    }
}
