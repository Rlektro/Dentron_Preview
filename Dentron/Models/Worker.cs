namespace Dentron.Models;

internal class Worker
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public bool IsArchived { get; set; }
}
