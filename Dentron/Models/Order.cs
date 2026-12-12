namespace Dentron.Models;

internal class Order
{
    public int OrderId { get; set; }
    public required string Number { get; set; }
    public required int ClientId { get; set; }
    public required int DoctorId { get; set; }
    public required int PatientId { get; set; }
    public required int StatusId { get; set; }
    public required DateOnly OrderDate { get; set; }
    public required DateOnly CreateDate { get; set; }
    public required DateTime DueDate { get; set; }
    public decimal? Discount { get; set; }
    public string? ToothShade { get; set; }
    public string? Description { get; set; }
    public DateOnly? ClosedDate { get; set; }
    public DateOnly? SentDate { get; set; }
    public DateOnly? PaidDate { get; set; }
    public int Version { get; set; } = 1;
    public ICollection<OrderWork> Positions { get; } = [];
    public ICollection<OrderHistory> History { get; } = [];

    public Client Client { get; set; } = null!;
    public Doctor Doctor { get; set; } = null!;
    public Patient Patient { get; set; } = null!;
    public OrderStatus Status { get; set; } = null!;
}
