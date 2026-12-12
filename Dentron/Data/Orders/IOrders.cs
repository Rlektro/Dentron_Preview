namespace Dentron.Data.Orders;

internal record WorkEntry(int WorkId, string? ToothNumber, int Count, decimal Price);

internal sealed record NewOrder
{
    public required Guid DraftId { get; init; }
    public required int ClientId { get; init; }
    public required int DoctorId { get; init; }
    public required int PatientId { get; init; }
    public required DateTime DueDate { get; init; }
    public required decimal Discount { get; init; }
    public required IReadOnlyList<WorkEntry> Positions { get; init; }
}

internal record ClientTerms(int[] DoctorIds, int[] PatientIds, Dictionary<int, decimal> Prices);
internal record SavedOrder(int OrderId, string Number, int Version);

internal record OrderDetails(string Number, int Version, bool Closed, int ClientId, int DoctorId,
    int PatientId, DateTime DueDate, decimal? Discount, IReadOnlyList<WorkEntry> Positions,
    IReadOnlyList<OrderHistoryEntry> History);
internal record OrderHistoryEntry(int Version, DateTime ChangedAt, string ChangeType,
    string Changes, IReadOnlyList<OrderHistoryWork> Positions);
internal record OrderHistoryWork(string Name, string? ToothNumber, int Count, decimal Price);

internal interface IOrders : IOrderService
{
    Task<ClientTerms> GetClientTermsAsync(int clientId);
    Task<SavedOrder> CreateAsync(NewOrder input);
    Task<OrderDetails> ReadAsync(int id);
    Task<SavedOrder> UpdateAsync(int id, int version, NewOrder input);
    Task<SavedOrder> CloseAsync(int id, int version);
}
