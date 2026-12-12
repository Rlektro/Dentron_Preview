namespace Dentron.Models;

internal class OrderWork
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public required int WorkId { get; set; }
    public string? ToothNumber { get; set; }
    public required decimal Price { get; set; }
    public required int Count { get; set; }

    public Order Order { get; set; } = null!;
    public Work Work { get; set; } = null!;
}
