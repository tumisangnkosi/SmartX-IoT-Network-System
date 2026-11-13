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

    // Unique identifier used to associate actions with this alert.
    public Guid CorrelationId { get; set; } = Guid.NewGuid();

    // Identifies the fault or event that generated the alert.
    public string AlertType { get; set; } = string.Empty;

    public int SensorDeviceId { get; set; }

    public AlertSeverity Severity { get; set; }

    public string Message { get; set; } = string.Empty;

    public DateTime TimestampUtc { get; set; }
}
