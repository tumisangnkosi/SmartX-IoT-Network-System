namespace SmartX.Api.Models;

/// <summary>
/// Stores an operator action and the alert that prompted it.
/// Used by the prediction service to learn common responses.
/// </summary>
public class AlertActionHistory
{
    public int Id { get; set; }

    // Identifies the exact alert associated with this action.
    public Guid AlertCorrelationId { get; set; }

    // Identifies the type of fault that generated the alert.
    public string AlertType { get; set; } = string.Empty;

    public int SensorDeviceId { get; set; }

    // Either "Command" or "Search".
    public string ActionType { get; set; } = string.Empty;

    // The command type or search term.
    public string ActionValue { get; set; } = string.Empty;

    // The resulting state for commands, if applicable.
    public string? CommandState { get; set; }

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
}
