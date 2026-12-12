namespace Dentron.Models;

internal class OrderStatus
{
    public const string ClosedCode = "Closed";

    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Color { get; set; }
    public bool IsArchived { get; set; }
    public string? SystemCode { get; private set; }
    public bool IsSystem => SystemCode is not null;

    internal void MarkAsClosedStatus() => SystemCode = ClosedCode;

    public ICollection<Order> Orders { get; } = [];
}
