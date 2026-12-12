using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Dentron.Models;

[Index(nameof(Name), nameof(Unit), IsUnique = true)]
internal class Material
{
    public int Id { get; set; }
    [MaxLength(120)] public required string Name { get; set; }
    [MaxLength(20)] public required string Unit { get; set; }
    [ConcurrencyCheck] public int Version { get; set; }
}

internal class MaterialMovement
{
    public int Id { get; set; }
    public int MaterialId { get; set; }
    public DateOnly MovementDate { get; set; }
    [Column(TypeName = "DECIMAL(18,3)"), Precision(18, 3)]
    public decimal Quantity { get; set; }
    [Precision(18, 2)] public decimal? Price { get; set; }
    [MaxLength(120)] public string? Supplier { get; set; }
    [MaxLength(60)] public string? Invoice { get; set; }
    [MaxLength(250)] public string? Reason { get; set; }
    public Material Material { get; set; } = null!;
}

[PrimaryKey(nameof(IssueId), nameof(ReceiptId))]
internal class MaterialAllocation
{
    public int IssueId { get; set; }
    public int ReceiptId { get; set; }
    [Column(TypeName = "DECIMAL(18,3)"), Precision(18, 3)]
    public decimal Quantity { get; set; }
    public MaterialMovement Receipt { get; set; } = null!;
    public MaterialMovement Issue { get; set; } = null!;
}
