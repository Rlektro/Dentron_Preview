namespace Dentron.Models;

internal class Doctor
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public bool IsArchived { get; set; }

    public ICollection<Order> Orders { get; } = [];
    public ICollection<ClientDoctor> Clients { get; } = [];
}
