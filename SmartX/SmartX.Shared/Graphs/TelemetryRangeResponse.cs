using SmartX.Shared.Models;

namespace SmartX.Shared.Graphs;

public sealed class TelemetryRangeResponse
{
    public int SensorDeviceId { get; set; }

    public DateTime FromUtc { get; set; }

    public DateTime ToUtc { get; set; }

    public int TotalReadings { get; set; }

    public int TreeCount { get; set; }

    public int TreeHeight { get; set; }

    public List<TelemetryReadingRecord> Readings { get; set; }
        = new();
}
