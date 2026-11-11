namespace SmartX.Shared.Models;

public class DeviceCommand
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public int SensorDeviceId { get; set; }

    public string CommandType { get; set; } = "";

    public string PreviousState { get; set; } = "";

    public string NewState { get; set; } = "";

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    public bool IsUndone { get; set; }
}
