using Microsoft.EntityFrameworkCore;

namespace Dentron.Models;

[PrimaryKey(nameof(OrderId), nameof(Version))]
[Index(nameof(DraftId), IsUnique = true)]
internal class OrderHistory
{
    public int OrderId { get; set; }
    public required int Version { get; set; }
    public Guid? DraftId { get; set; }
    public required DateTime ChangedAt { get; set; }
    public required string ChangeType { get; set; }
    public required string SnapshotJson { get; set; }

    public Order Order { get; set; } = null!;
}
