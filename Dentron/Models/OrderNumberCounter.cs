namespace Dentron.Models;

internal class OrderNumberCounter
{
    // Ноль зарезервирован для общей последовательности, остальные ключи — ID заказчиков.
    public const int Global = 0;
    public int Id { get; set; }
    public long LastNumber { get; set; }
}
