using System.ComponentModel.DataAnnotations;
using SmartX.Shared.Models;

namespace SmartX.Shared.Dto;

/// <summary>
/// Flat wire format for an incoming telemetry reading. Only ONE of
/// FloatValue/IntValue/BoolValue is populated, selected by Kind — the
/// API uses Kind to reconstruct the correct TelemetryPacket&lt;T&gt;
/// internally, since generic type parameters cannot survive JSON.
/// </summary>
public class TelemetryReadingDto
{
    [Required]
    public int SensorDeviceId { get; set; }

    [Required]
    public TelemetryKind Kind { get; set; }

    public float? FloatValue { get; set; }
    public int? IntValue { get; set; }
    public bool? BoolValue { get; set; }
}

