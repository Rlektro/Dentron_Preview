namespace Dentron.Models;

internal enum OrderNumberingMode { Global, PerClient }

internal class LabSettings
{
    public int Id { get; set; } = 1;
    public int DefaultOrderStatusId { get; set; }
    public OrderNumberingMode OrderNumberingMode { get; set; }
}
