using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dentron.Data.Catalogs;
using Dentron.Data.Orders;
using System.Collections.ObjectModel;
using System.Globalization;

namespace Dentron.Orders;

internal partial class OrderCardViewModel : ObservableObject
{
    private readonly IOrders _orders;
    private readonly ICatalogs _catalogs;
    private readonly Func<SavedOrder, Task> _onSaved;
    private ClientTerms? _terms;
    private NewOrder? _lastAttempt;
    private int _revision;
    private int _version;
    private bool _closed;
    private bool _opening;

    public OrderCardViewModel(IOrders orders, ICatalogs catalogs, Func<SavedOrder, Task> onSaved)
    {
        _orders = orders;
        _catalogs = catalogs;
        _onSaved = onSaved;
    }

    public ObservableCollection<OrderPositionViewModel> Positions { get; } = [];
    public ObservableCollection<OrderHistoryEntry> History { get; } = [];

    [ObservableProperty] private IReadOnlyList<CatalogRow> clients = [];
    [ObservableProperty] private IReadOnlyList<CatalogRow> doctors = [];
    [ObservableProperty] private IReadOnlyList<CatalogRow> patients = [];
    [ObservableProperty] private IReadOnlyList<CatalogRow> works = [];
    [ObservableProperty] private CatalogRow? client;
    [ObservableProperty] private CatalogRow? doctor;
    [ObservableProperty] private CatalogRow? patient;
    [ObservableProperty] private CatalogRow? work;
    [ObservableProperty] private DateTime? dueDate;
    [ObservableProperty] private string discount = "0";
    [ObservableProperty] private string? error;
    [ObservableProperty] private string heading = "Новый наряд";
    [ObservableProperty] private bool canEdit;
    [ObservableProperty] private bool canAddWork;
    [ObservableProperty] private bool canChangeClient = true;
    [ObservableProperty] private decimal? total = 0;

    public int? OrderId { get; private set; }

    private string? _savedInput;

    private string CaptureInput() => System.Text.Json.JsonSerializer.Serialize(new
    {
        Client = Client?.Id, Doctor = Doctor?.Id, Patient = Patient?.Id, DueDate, Discount,
        Positions = Positions.Select(item => new { item.Work.Id, item.ToothNumber, item.Count, item.Price })
    });

    public bool TryBeginClose(int version)
    {
        if (!CanEdit || _version != version || _savedInput != CaptureInput())
            return false;

        CanEdit = false;
        return true;
    }

    public void CancelClose() => CanEdit = !_closed;

    public async Task OpenAsync(int id)
    {
        CanEdit = false;
        Error = null;
        Positions.Clear();
        History.Clear();
        OrderId = id;
        _opening = true;
        CanChangeClient = false;
        Heading = "Загрузка наряда…";
        try
        {
            var data = await _orders.ReadAsync(id);
            _version = data.Version;
            _closed = data.Closed;
            foreach (var entry in data.History)
                History.Add(entry);
            Heading = $"Наряд № {data.Number}" + (_closed ? " · закрыт" : $" · версия {_version}");
            Clients = await _catalogs.GetRowsAsync(CatalogKind.Clients);
            Doctors = await ActiveAsync(CatalogKind.Doctors, data.DoctorId);
            Patients = await ActiveAsync(CatalogKind.Patients);
            var allWorks = await _catalogs.GetRowsAsync(CatalogKind.Works);
            Works = allWorks.Where(work => !work.IsArchived).ToArray();
            Client = Clients.Single(item => item.Id == data.ClientId);
            Doctor = Doctors.Single(item => item.Id == data.DoctorId);
            Patient = Patients.Single(item => item.Id == data.PatientId);
            DueDate = data.DueDate;
            Discount = (data.Discount ?? 0m).ToString("0.##");
            foreach (var entry in data.Positions)
            {
                var work = allWorks.Single(item => item.Id == entry.WorkId);
                Positions.Add(new OrderPositionViewModel(work, entry.Price, CalculateTotal)
                {
                    Count = entry.Count.ToString(),
                    ToothNumber = entry.ToothNumber ?? string.Empty
                });
            }
            CalculateTotal();
            _savedInput = CaptureInput();
            CanEdit = !_closed;
        }
        catch (Exception exception)
        {
            Heading = "Наряд недоступен";
            Report(exception, "Не удалось открыть наряд. Закройте вкладку и повторите попытку.");
        }
        finally
        {
            _opening = false;
        }
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        CanEdit = false;
        Error = null;
        var clientId = Client?.Id;
        var doctorId = Doctor?.Id;
        var patientId = Patient?.Id;
        var previousDiscount = Discount;
        try
        {
            Clients = await ActiveAsync(CatalogKind.Clients, clientId);
            Doctors = await ActiveAsync(CatalogKind.Doctors, doctorId);
            Patients = await ActiveAsync(CatalogKind.Patients);
            Works = await ActiveAsync(CatalogKind.Works);
            Client = null;
            Client = Clients.FirstOrDefault(item => item.Id == clientId);
            if (Client is not null)
                Discount = previousDiscount;
            Doctor = Doctors.FirstOrDefault(item => item.Id == doctorId);
            Patient = Patients.FirstOrDefault(item => item.Id == patientId);
            if (Clients.Count == 0 || Doctors.Count == 0 || Patients.Count == 0 || Works.Count == 0)
                Error = "Заполните справочники клиентов, врачей, пациентов и работ, затем обновите список.";
        }
        catch (Exception exception)
        {
            Report(exception, "Не удалось загрузить справочники. Повторите обновление.");
        }
        finally
        {
            CanEdit = !_closed;
        }
    }

    private async Task<CatalogRow[]> ActiveAsync(CatalogKind kind, int? keepId = null)
    {
        var rows = await _catalogs.GetRowsAsync(kind);
        return rows.Where(row => !row.IsArchived || row.Id == keepId).ToArray();
    }

    partial void OnClientChanged(CatalogRow? value)
    {
        int revision = ++_revision;
        CanAddWork = false;
        _terms = null;
        if (value is null)
            return;

        Discount = (value.DefaultDiscount ?? 0m).ToString("0.##");
        _ = LoadTermsAsync(value.Id, revision);
    }

    private async Task LoadTermsAsync(int clientId, int revision)
    {
        try
        {
            var terms = await _orders.GetClientTermsAsync(clientId);
            if (revision != _revision) return;
            _terms = terms;
            var selectedDoctor = Doctor;
            var selectedPatient = Patient;
            Doctors = Doctors.OrderByDescending(row => terms.DoctorIds.Contains(row.Id)).ThenBy(row => row.Name).ToArray();
            Patients = Patients.OrderByDescending(row => terms.PatientIds.Contains(row.Id)).ThenBy(row => row.Name).ToArray();
            Doctor = selectedDoctor;
            Patient = selectedPatient;
            CanAddWork = true;
        }
        catch (Exception exception)
        {
            if (revision == _revision)
                Report(exception, "Не удалось получить цены заказчика. Обновите справочники.");
        }
    }

    [RelayCommand]
    private void AddWork()
    {
        if (Work is null || Client is null || _terms is null)
        {
            Error = "Выберите заказчика и работу.";
            return;
        }
        decimal? price = _terms.Prices.TryGetValue(Work.Id, out var individual) ? individual : Work.Price;
        var position = new OrderPositionViewModel(Work, price, CalculateTotal);
        Positions.Add(position);
        CanChangeClient = false;
        Error = null;
        CalculateTotal();
    }

    [RelayCommand]
    private void RemoveWork(OrderPositionViewModel position)
    {
        Positions.Remove(position);
        CanChangeClient = OrderId is null && Positions.Count == 0;
        CalculateTotal();
    }

    partial void OnDiscountChanged(string value) => CalculateTotal();

    internal static decimal? ReadAmount(string input)
    {
        if (decimal.TryParse(input.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint |
            NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var amount)
            && amount is > -10000000000000000m and < 10000000000000000m && decimal.Round(amount, 2) == amount)
            return amount;

        return null;
    }

    private decimal? DiscountValue => string.IsNullOrWhiteSpace(Discount) ? 0m : ReadAmount(Discount);

    private void CalculateTotal()
    {
        Total = null;
        if (DiscountValue is not decimal percent || Positions.Any(item => item.Subtotal is null))
            return;
        try
        {
            Total = OrderPricing.Total(Positions.Sum(item => item.Subtotal!.Value), percent);
        }
        catch (OverflowException)
        {
            Error = "Слишком большая сумма.";
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (!CanEdit || _opening || _closed) return;
        if (Client is null || Doctor is null || Patient is null || DueDate is null || Positions.Count == 0)
        {
            Error = "Укажите заказчика, врача, пациента, срок и добавьте хотя бы одну работу.";
            return;
        }
        if (Total is null || DiscountValue is not decimal percent)
        {
            Error = "Проверьте скидку, количество и цену каждой работы.";
            return;
        }

        var input = new NewOrder
        {
            DraftId = Guid.NewGuid(),
            ClientId = Client.Id,
            DoctorId = Doctor.Id,
            PatientId = Patient.Id,
            DueDate = DueDate.Value,
            Discount = percent,
            Positions = Positions.Select(item => item.ToEntry()).ToArray()
        };
        if (_lastAttempt is not null && _lastAttempt.Positions.SequenceEqual(input.Positions)
            && (_lastAttempt with { DraftId = input.DraftId, Positions = input.Positions }) == input)
            input = _lastAttempt;
        _lastAttempt = input;

        CanEdit = false;
        Error = null;
        try
        {
            var saved = OrderId.HasValue
                ? await _orders.UpdateAsync(OrderId.Value, _version, input)
                : await _orders.CreateAsync(input);
            OrderId = saved.OrderId;
            _version = saved.Version;
            CanChangeClient = false;
            Heading = $"Наряд № {saved.Number} · версия {_version}";
            _savedInput = CaptureInput();
            await _onSaved(saved);
            try
            {
                var details = await _orders.ReadAsync(saved.OrderId);
                History.Clear();
                foreach (var entry in details.History)
                    History.Add(entry);
            }
            catch (Exception exception)
            {
                Report(exception, "Наряд сохранён. Для обновления истории откройте карточку заново.");
            }
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            Error = "Наряд изменён в другой сессии. Ввод сохранён в этой вкладке.";
        }
        catch (Exception exception)
        {
            Report(exception, "Не удалось сохранить или обновить данные. Проверьте таблицу нарядов.");
        }
        finally
        {
            CanEdit = true;
        }
    }

    private void Report(Exception exception, string message)
    {
        System.Diagnostics.Trace.TraceError(exception.ToString());
        Error = message;
    }
}
