namespace SmartX.Shared.Models;

/// <summary>
/// A flattened, storable/displayable representation of one telemetry
/// reading, produced after the API has processed the raw value through
/// the appropriate TelemetryPacket&lt;T&gt;.
/// </summary>
public class TelemetryReadingRecord
{
    public int SensorDeviceId { get; set; }
    public TelemetryKind Kind { get; set; }
    public string DisplayValue { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
}
