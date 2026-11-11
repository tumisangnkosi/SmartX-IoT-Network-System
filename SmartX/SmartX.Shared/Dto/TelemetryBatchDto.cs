namespace SmartX.Shared.Dto;

/// <summary>
/// A set of raw telemetry batches (e.g. one polling cycle each),
/// deserialized straight into a jagged array — each batch can have
/// a different number of readings.
/// </summary>
public class TelemetryBatchDto
{
    public int SensorDeviceId { get; set; }
    public float[][] Batches { get; set; } = Array.Empty<float[]>();
}