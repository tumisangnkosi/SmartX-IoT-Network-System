namespace SmartX.Shared.Dto;

/// <summary>
/// Request to combine two sensor readings using TelemetryPacket&lt;float&gt;'s
/// overloaded operators — mirrors the brief's example: Meter3 = Meter1 + Meter2.
/// </summary>
public class AggregateRequestDto
{
    public int SensorAId { get; set; }
    public float ValueA { get; set; }

    public int SensorBId { get; set; }
    public float ValueB { get; set; }
}
