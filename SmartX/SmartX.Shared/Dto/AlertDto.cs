namespace SmartX.Shared.Dto;

public enum AlertSeverity
{
    Info,
    Warning,
    Critical
}

/// <summary>
/// A single mesh health event, generated when an ingested reading
/// breaches a threshold or represents a notable state change.
/// </summary>
public class AlertDto
{
    public int Id { get; set; }
    public int SensorDeviceId { get; set; }
    public AlertSeverity Severity { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
}