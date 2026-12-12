namespace Dentron.Models;

internal class Client
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal? DefaultDiscount { get; set; }
    public bool IsArchived { get; set; }

    public ICollection<Order> Orders { get; } = [];
    public ICollection<ClientDoctor> Doctors { get; } = [];
    public ICollection<ClientWorkPrice> WorkPrices { get; } = [];
}
