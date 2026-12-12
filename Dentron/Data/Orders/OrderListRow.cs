namespace Dentron.Data.Orders;

internal sealed record OrderListRow
{
    public required int Version { get; init; }
    public required int OrderId { get; init; }
    public required string Number { get; init; }
    public required DateOnly OrderDate { get; init; }

    public required string Client { get; init; }
    public required int ClientId { get; init; }
    public required string Doctor { get; init; }
    public required string Patient { get; init; }

    public required DateTime DueDate { get; init; }
    public DateOnly? ClosedDate { get; init; }
    public DateOnly? PaidDate { get; init; }

    public required string Status { get; init; }
    public required decimal Total { get; init; }
}
