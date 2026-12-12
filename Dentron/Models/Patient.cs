namespace Dentron.Models;

internal class Patient
{
    public int Id { get; set; }
    public required string FullName { get; set; }

    public ICollection<Order> Orders { get; } = [];
}
