namespace Dentron.Models;

internal class Work
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Tag { get; set; }
    public decimal? Price { get; set; }
    public bool IsArchived { get; set; }

    public ICollection<OrderWork> OrderWorks { get; } = [];
    public ICollection<ClientWorkPrice> ClientPrices { get; } = [];
}
