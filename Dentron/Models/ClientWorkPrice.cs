using Microsoft.EntityFrameworkCore;

namespace Dentron.Models;

[PrimaryKey(nameof(ClientId), nameof(WorkId))]
internal class ClientWorkPrice
{
    public int ClientId { get; set; }
    public int WorkId { get; set; }
    public required decimal Price { get; set; }

    public Client Client { get; set; } = null!;
    public Work Work { get; set; } = null!;
}
