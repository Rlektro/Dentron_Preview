namespace Dentron.Workspace;

internal static class WorkspaceDocumentKeys
{
    public const string AllOrders = "orders/all";

    public const string Clients = "catalogs/clients";

    public const string Doctors = "catalogs/doctors";

    public static string OrderCard(int orderId)
        => $"orders/card/{orderId}";
}
