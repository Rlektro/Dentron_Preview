using Dentron.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.Json;

namespace Dentron.Data.Orders;

internal sealed class EfOrders : EfOrderService, IOrders
{
    private readonly IDbContextFactory<DentronDbContext> _factory;

    public EfOrders(IDbContextFactory<DentronDbContext> factory) : base(factory)
    {
        _factory = factory;
    }

    public async Task<ClientTerms> GetClientTermsAsync(int clientId)
    {
        using var db = _factory.CreateDbContext();
        var doctors = await db.ClientDoctors.Where(link => link.ClientId == clientId)
            .Select(link => link.DoctorId).ToArrayAsync();
        var patients = await db.Orders.Where(order => order.ClientId == clientId)
            .Select(order => order.PatientId).Distinct().ToArrayAsync();
        var prices = await db.ClientWorkPrices.Where(price => price.ClientId == clientId)
            .ToDictionaryAsync(price => price.WorkId, price => price.Price);
        return new ClientTerms(doctors, patients, prices);
    }

    public static async Task InitializeSettingsAsync(DentronDbContext db)
    {
        if (await db.LabSettings.AnyAsync())
            return;

        var statuses = await db.OrderStatuses.Where(status => !status.IsArchived && status.SystemCode == null)
            .OrderBy(status => status.Id).ToListAsync();
        var initial = statuses.FirstOrDefault(status => status.Name == "Новый") ?? statuses.FirstOrDefault();
        if (initial is null)
        {
            initial = new OrderStatus { Name = "Новый", Color = "#5278B8" };
            db.OrderStatuses.Add(initial);
            await db.SaveChangesAsync();
        }

        db.LabSettings.Add(new LabSettings { DefaultOrderStatusId = initial.Id });
        await db.SaveChangesAsync();
    }

    public async Task<OrderDetails> ReadAsync(int id)
    {
        using var db = _factory.CreateDbContext();
        var order = await db.Orders.AsNoTracking().Include(item => item.Positions)
            .Include(item => item.Status).SingleAsync(item => item.OrderId == id);
        var positions = order.Positions.OrderBy(item => item.Id)
            .Select(item => new WorkEntry(item.WorkId, item.ToothNumber, item.Count, item.Price)).ToArray();
        var history = await ReadHistoryAsync(db, id);
        return new OrderDetails(order.Number, order.Version,
            order.ClosedDate.HasValue || order.Status.SystemCode == OrderStatus.ClosedCode,
            order.ClientId, order.DoctorId, order.PatientId, order.DueDate, order.Discount, positions, history);
    }

    public async Task<SavedOrder> CloseAsync(int id, int version)
    {
        using var db = _factory.CreateDbContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var order = await db.Orders.Include(item => item.Positions).Include(item => item.Status)
            .SingleAsync(item => item.OrderId == id);
        if (order.Version != version)
            throw new DbUpdateConcurrencyException();
        if (order.ClosedDate.HasValue || order.Status.SystemCode == OrderStatus.ClosedCode)
            throw new InvalidOperationException("Наряд уже закрыт.");

        var closed = await db.OrderStatuses.SingleAsync(status =>
            status.SystemCode == OrderStatus.ClosedCode && !status.IsArchived);
        order.StatusId = closed.Id;
        order.ClosedDate = DateOnly.FromDateTime(DateTime.Today);
        order.Version++;

        var snapshot = CreateSnapshot(order);
        db.OrderHistory.Add(new OrderHistory
        {
            OrderId = id, Version = order.Version, ChangedAt = DateTime.Now,
            ChangeType = "Закрытие", SnapshotJson = snapshot
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new SavedOrder(id, order.Number, order.Version);
    }

    public Task<SavedOrder> CreateAsync(NewOrder input) => SaveAsync(input, null, 0);

    public Task<SavedOrder> UpdateAsync(int id, int version, NewOrder input) => SaveAsync(input, id, version);

    private async Task<SavedOrder> SaveAsync(NewOrder input, int? id, int version)
    {
        if (input.DraftId == Guid.Empty || input.DueDate == default || input.Positions.Count == 0)
            throw new ArgumentException("Заполните срок и добавьте работу.");
        if (input.Positions.Any(item => item.Count <= 0 || item.Price < 0 || decimal.Round(item.Price, 2) != item.Price)
            || decimal.Round(input.Discount, 2) != input.Discount)
            throw new ArgumentException("Проверьте количество, цену и скидку.");

        using var db = _factory.CreateDbContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var saved = await db.OrderHistory.Where(change => change.DraftId == input.DraftId)
            .Select(change => new SavedOrder(change.OrderId, change.Order.Number, change.Version)).SingleOrDefaultAsync();
        if (saved is not null)
            return saved;

        var settings = await db.LabSettings.SingleAsync();
        Order order;
        if (id.HasValue)
        {
            order = await db.Orders.Include(item => item.Positions).Include(item => item.Status)
                .SingleAsync(item => item.OrderId == id.Value);
            if (order.ClosedDate.HasValue || order.Status.SystemCode == OrderStatus.ClosedCode)
                throw new ArgumentException("Закрытый наряд нельзя изменить.");
            if (order.Version != version)
                throw new DbUpdateConcurrencyException();
            if (order.ClientId != input.ClientId)
                throw new ArgumentException("Смена заказчика пока недоступна.");
        }
        else
        {
            var today = DateOnly.FromDateTime(DateTime.Today);
            order = new Order
            {
                ClientId = input.ClientId, DoctorId = input.DoctorId, PatientId = input.PatientId,
                StatusId = settings.DefaultOrderStatusId, CreateDate = today, OrderDate = today,
                DueDate = input.DueDate.Date,
                Number = await NextNumberAsync(db, settings.OrderNumberingMode, input.ClientId)
            };
        }

        var workIds = input.Positions.Select(item => item.WorkId).Distinct()
            .Except(order.Positions.Select(item => item.WorkId)).ToArray();
        if (!id.HasValue && !await db.Clients.AnyAsync(client => client.Id == input.ClientId && !client.IsArchived)
            || (!id.HasValue || order.DoctorId != input.DoctorId) &&
                !await db.Doctors.AnyAsync(doctor => doctor.Id == input.DoctorId && !doctor.IsArchived)
            || !await db.Patients.AnyAsync(patient => patient.Id == input.PatientId)
            || !id.HasValue && !await db.OrderStatuses.AnyAsync(status => status.Id == settings.DefaultOrderStatusId &&
                !status.IsArchived && status.SystemCode == null)
            || workIds.Length > 0 && await db.Works.CountAsync(work => workIds.Contains(work.Id) && !work.IsArchived) != workIds.Length)
            throw new ArgumentException("Проверьте доступность записей справочников и начального статуса.");

        if (!await db.ClientDoctors.AnyAsync(link => link.ClientId == input.ClientId && link.DoctorId == input.DoctorId))
            db.ClientDoctors.Add(new ClientDoctor { ClientId = input.ClientId, DoctorId = input.DoctorId });

        if (id.HasValue)
        {
            order.Version++;
            order.DoctorId = input.DoctorId;
            order.PatientId = input.PatientId;
            order.DueDate = input.DueDate.Date.Add(order.DueDate.TimeOfDay);
            db.OrderWorks.RemoveRange(order.Positions.ToArray());
        }
        else
            db.Orders.Add(order);

        order.Discount = input.Discount;

        foreach (var item in input.Positions)
        {
            db.OrderWorks.Add(new OrderWork
            {
                Order = order,
                WorkId = item.WorkId,
                Price = item.Price,
                Count = item.Count,
                ToothNumber = item.ToothNumber
            });
        }

        await db.SaveChangesAsync();

        db.OrderHistory.Add(new OrderHistory
        {
            OrderId = order.OrderId,
            Version = order.Version,
            DraftId = input.DraftId,
            ChangedAt = DateTime.Now,
            ChangeType = id.HasValue ? "Изменение" : "Создание",
            SnapshotJson = CreateSnapshot(order, input.Positions)
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return new SavedOrder(order.OrderId, order.Number, order.Version);
    }

    private static string CreateSnapshot(Order order, IReadOnlyList<WorkEntry>? savedPositions = null) => JsonSerializer.Serialize(new
    {
        order.OrderId, order.Number, order.Version, order.OrderDate, order.CreateDate,
        order.ClientId, order.PatientId, order.DoctorId, order.StatusId, order.DueDate,
        order.Discount, order.ClosedDate, order.SentDate, order.PaidDate,
        order.Description, order.ToothShade,
        Positions = savedPositions ?? order.Positions.OrderBy(position => position.Id)
            .Select(position => new WorkEntry(position.WorkId, position.ToothNumber, position.Count, position.Price)).ToArray()
    });

    private sealed record Snapshot(string Number, int ClientId, int DoctorId, int PatientId,
        int StatusId, DateTime DueDate, decimal? Discount, DateOnly? ClosedDate, WorkEntry[] Positions);

    private static async Task<List<OrderHistoryEntry>> ReadHistoryAsync(DentronDbContext db, int id)
    {
        var rows = await db.OrderHistory.AsNoTracking().Where(change => change.OrderId == id)
            .OrderBy(change => change.Version).ToArrayAsync();
        var history = new List<OrderHistoryEntry>();
        if (rows.Length == 0) return history;

        var snapshots = rows.Select(row =>
        {
            try
            {
                using var json = JsonDocument.Parse(row.SnapshotJson);
                var root = json.RootElement;
                var content = root.ValueKind == JsonValueKind.String ? root.GetString() : row.SnapshotJson;
                return JsonSerializer.Deserialize<Snapshot>(content ?? "");
            }
            catch (JsonException) { return null; }
        }).ToArray();

        var valid = snapshots.OfType<Snapshot>().ToArray();
        var clientIds = valid.Select(item => item.ClientId).Distinct().ToArray();
        var doctorIds = valid.Select(item => item.DoctorId).Distinct().ToArray();
        var patientIds = valid.Select(item => item.PatientId).Distinct().ToArray();
        var statusIds = valid.Select(item => item.StatusId).Distinct().ToArray();
        var workIds = valid.SelectMany(item => item.Positions ?? []).Select(work => work.WorkId).Distinct().ToArray();
        var clients = await db.Clients.Where(item => clientIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name);
        var doctors = await db.Doctors.Where(item => doctorIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.FullName);
        var patients = await db.Patients.Where(item => patientIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.FullName);
        var statuses = await db.OrderStatuses.Where(item => statusIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name);
        var works = await db.Works.Where(item => workIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.Name);

        Snapshot? previous = null;
        for (int index = 0; index < rows.Length; index++)
        {
            var row = rows[index];
            var current = snapshots[index];
            if (current?.Positions is null)
            {
                history.Add(new(row.Version, row.ChangedAt, row.ChangeType, "Снимок недоступен", []));
                previous = null;
                continue;
            }
            var fields = new List<string>();
            if (previous == null || previous.Number != current.Number) fields.Add($"Наряд № {current.Number}");
            if (previous?.ClientId != current.ClientId) fields.Add($"Заказчик: {clients.GetValueOrDefault(current.ClientId, $"№ {current.ClientId}")}");
            if (previous?.DoctorId != current.DoctorId) fields.Add($"Врач: {doctors.GetValueOrDefault(current.DoctorId, $"№ {current.DoctorId}")}");
            if (previous?.PatientId != current.PatientId) fields.Add($"Пациент: {patients.GetValueOrDefault(current.PatientId, $"№ {current.PatientId}")}");
            if (previous?.StatusId != current.StatusId) fields.Add($"Статус: {statuses.GetValueOrDefault(current.StatusId, $"№ {current.StatusId}")}");
            if (previous?.DueDate != current.DueDate) fields.Add($"Срок: {current.DueDate:dd.MM.yyyy}");
            if (previous == null || previous.Discount != current.Discount) fields.Add($"Скидка: {current.Discount ?? 0:0.##}%");
            if (previous?.ClosedDate != current.ClosedDate) fields.Add(current.ClosedDate is null ? "Возвращён в работу" : $"Закрыт: {current.ClosedDate:dd.MM.yyyy}");
            bool changed = previous == null || !previous.Positions.SequenceEqual(current.Positions);
            if (changed) fields.Add("Состав работ после сохранения");
            if (fields.Count == 0) fields.Add("Без изменений");
            var positions = current.Positions.Select(work => new OrderHistoryWork(
                works.GetValueOrDefault(work.WorkId, $"Работа № {work.WorkId}"),
                work.ToothNumber, work.Count, work.Price)).ToArray();
            history.Add(new(row.Version, row.ChangedAt, row.ChangeType, string.Join(Environment.NewLine, fields), changed ? positions : []));
            previous = current;
        }
        history.Reverse();
        return history;
    }

    private static async Task<string> NextNumberAsync(DentronDbContext db, OrderNumberingMode mode, int clientId)
    {
        var global = await GetCounterAsync(db, OrderNumberCounter.Global);
        var client = await GetCounterAsync(db, clientId);
        var counter = mode == OrderNumberingMode.Global ? global : client;
        counter.LastNumber = checked(counter.LastNumber + 1);
        global.LastNumber = Math.Max(global.LastNumber, counter.LastNumber);

        if (mode == OrderNumberingMode.Global)
            client.LastNumber = Math.Max(client.LastNumber, global.LastNumber);
        return counter.LastNumber.ToString(CultureInfo.InvariantCulture);
    }

    private static async Task<OrderNumberCounter> GetCounterAsync(DentronDbContext db, int id)
    {
        var counter = await db.OrderNumberCounters.FindAsync(id);
        if (counter is not null)
            return counter;

        // Существующие буквенно-цифровые номера остаются без изменений.
        IQueryable<Order> orders = db.Orders;
        if (id != OrderNumberCounter.Global)
            orders = orders.Where(order => order.ClientId == id);

        counter = new OrderNumberCounter { Id = id };
        foreach (var number in await orders.Select(order => order.Number).ToListAsync())
        {
            if (long.TryParse(number, out var value))
                counter.LastNumber = Math.Max(counter.LastNumber, value);
        }
        db.OrderNumberCounters.Add(counter);
        return counter;
    }
}
