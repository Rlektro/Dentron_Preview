using Dentron.Data.Orders;
using Dentron.Models;
using Microsoft.EntityFrameworkCore;

namespace Dentron.Data;

internal static class DemoData
{
    public static string Path => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Dentron", "demo.fdb");

    public static async Task FillAsync(DentronDbContext db, IOrders orders)
    {
        var connection = new FirebirdSql.Data.FirebirdClient.FbConnectionStringBuilder(db.Database.GetConnectionString());
        if (!string.Equals(connection.Database, Path, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Для примеров нужна отдельная демонстрационная база.");

        if (await db.Clients.AnyAsync()) return;

        string[] clinics = ["Астра", "Белая линия", "Вектор", "Гармония", "Дентал Плюс",
            "ЕвроДент", "Жемчуг", "Здоровая улыбка", "Ирис", "Кристалл", "Лотос", "Медика",
            "Нова", "Орион", "Призма", "Радуга", "Сфера", "Трио", "Улыбка", "Формула"];
        string[] surnames = ["Белов", "Громов", "Лебедев", "Миронов", "Орлов", "Серов", "Волков",
            "Фомин", "Егоров", "Котов", "Быков", "Павлов", "Крылов", "Романов", "Дроздов",
            "Соколов", "Мельников", "Зайцев", "Новиков", "Иванов"];
        string[] works = ["Коронка из циркония", "Металлокерамическая коронка", "Винир",
            "Вкладка керамическая", "Коронка временная", "Модель гипсовая", "Капа ночная",
            "Капа для отбеливания", "Протез акриловый", "Протез бюгельный", "Ремонт протеза",
            "Перебазировка", "Индивидуальная ложка", "Восковое моделирование", "Абатмент",
            "Цифровая модель", "Печать модели", "Балка титановая", "Полировка", "Шина"];
        string[] materials = ["Гипс IV класса", "Воск", "Силикон", "Акрил", "Керамическая масса",
            "Фотополимер", "Мономер", "Изолятор", "Лак", "Очиститель", "Диск циркония",
            "Фреза", "Бор", "Щётка", "Полир", "Тигель", "Кисть", "Модельный штифт",
            "Диск отрезной", "Сменный фильтр"];
        var today = DateTime.Today;
        var entries = new List<NewOrder>();
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            for (int i = 0; i < clinics.Length; i++)
            {
                var client = new Client { Name = $"Клиника «{clinics[i]}»", DefaultDiscount = i % 4 * 5 };
                var doctor = new Doctor { FullName = $"{surnames[i]} Алексей Игоревич" };
                var patient = new Patient { FullName = $"{surnames[(i + 7) % 20]}а Елена Андреевна" };
                var work = new Work { Name = works[i], Price = 1200 + i * 250 };
                decimal price = work.Price.Value - 100;
                db.AddRange(client, doctor, patient, work,
                    new Worker { Name = $"{surnames[(i + 3) % 20]} Сергей Павлович" },
                    new ClientWorkPrice { Client = client, Work = work, Price = price },
                    new MaterialMovement
                    {
                        Material = new Material { Name = materials[i], Unit = i < 5 ? "г" : i < 10 ? "мл" : "шт" },
                        MovementDate = DateOnly.FromDateTime(today.AddDays(-i)),
                        Quantity = i < 10 ? 250 + i * 50 : 10 + i,
                        Price = 15 + i * 12, Supplier = i % 2 == 0 ? "ТехноДент" : "ДентСнаб",
                        Invoice = $"ДМ-{i + 1:000}"
                    });
                await db.SaveChangesAsync();
                entries.Add(new NewOrder
                {
                    DraftId = Guid.NewGuid(), ClientId = client.Id, DoctorId = doctor.Id, PatientId = patient.Id,
                    DueDate = today.AddDays(i % 8), Discount = client.DefaultDiscount.Value,
                    Positions = [new WorkEntry(work.Id, $"{1 + i / 5}{1 + i % 5}", 1 + i % 3, price)]
                });
            }
            await transaction.CommitAsync();
        }
        foreach (var entry in entries)
        {
            var saved = await orders.CreateAsync(entry);
            if (saved.OrderId % 3 == 0)
                await orders.CloseAsync(saved.OrderId, saved.Version);
        }
    }
}
