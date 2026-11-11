using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Shared.Generics;

/// <summary>
/// Wrapper for boolean telemetry (e.g. valve open/closed).
/// Kept separate from TelemetryPacket&lt;T&gt; because bool has no
/// meaningful arithmetic — INumber&lt;T&gt; intentionally excludes it.
/// </summary>
public readonly struct BoolTelemetryPacket
{
    public bool Value { get; }
    public string SensorId { get; }
    public DateTime TimestampUtc { get; }

    public BoolTelemetryPacket(bool value, string sensorId, DateTime? timestampUtc = null)
    {
        Value = value;
        SensorId = sensorId;
        TimestampUtc = timestampUtc ?? DateTime.UtcNow;
    }

    // Logical comparison overload: e.g. Valve1 == Valve2 (both open, or both matching state)
    public static bool operator ==(BoolTelemetryPacket left, BoolTelemetryPacket right)
        => left.Value == right.Value;

    public static bool operator !=(BoolTelemetryPacket left, BoolTelemetryPacket right)
        => !(left == right);

    public override bool Equals(object? obj)
        => obj is BoolTelemetryPacket other && this == other;

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => $"[{SensorId}] {(Value ? "OPEN" : "CLOSED")} @ {TimestampUtc:HH:mm:ss}";
}
