using Microsoft.EntityFrameworkCore;

namespace Dentron.Models;

[PrimaryKey(nameof(ClientId), nameof(DoctorId))]
internal class ClientDoctor
{
    public int ClientId { get; set; }
    public int DoctorId { get; set; }

    public Client Client { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
}
