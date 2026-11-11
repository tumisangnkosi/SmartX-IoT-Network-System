namespace SmartX.Shared.Models;

public class DeviceSearchRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string SearchTerm { get; set; } = "";

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
}
