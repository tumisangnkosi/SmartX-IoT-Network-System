using System;
using System.Numerics;


namespace SmartX.Shared.Generics;

/// <summary>
/// Generic wrapper for a single telemetry reading. T is constrained to
/// value types implementing INumber&lt;T&gt; (int, float, double, etc.),
/// so arithmetic operators work without boxing/unboxing and without
/// runtime type checks — the compiler generates a specialised version
/// of this type for each T used (e.g. TelemetryPacket&lt;float&gt;,
/// TelemetryPacket&lt;int&gt;), each storing its Value inline.
/// </summary>
/// <typeparam name="T">A numeric struct type, e.g. int, float, double.</typeparam>
public readonly struct TelemetryPacket<T> where T : struct, INumber<T>
{
    public T Value { get; }
    public string SensorId { get; }
    public DateTime TimestampUtc { get; }

    public TelemetryPacket(T value, string sensorId, DateTime? timestampUtc = null)
    {
        Value = value;
        SensorId = sensorId;
        TimestampUtc = timestampUtc ?? DateTime.UtcNow;
    }

    // --- Operator overloading ---
    // Aggregation: e.g. Meter3 = Meter1 + Meter2 (combined load of two smart meters)
    public static TelemetryPacket<T> operator +(TelemetryPacket<T> left, TelemetryPacket<T> right)
        => new(left.Value + right.Value, $"{left.SensorId}+{right.SensorId}");

    // Delta: e.g. difference in reading between two points in time
    public static TelemetryPacket<T> operator -(TelemetryPacket<T> left, TelemetryPacket<T> right)
        => new(left.Value - right.Value, $"{left.SensorId}-{right.SensorId}");

    // Comparison overloads: lets you write "if (reading1 > threshold)" directly
    public static bool operator >(TelemetryPacket<T> left, TelemetryPacket<T> right)
        => left.Value > right.Value;

    public static bool operator <(TelemetryPacket<T> left, TelemetryPacket<T> right)
        => left.Value < right.Value;

    public override string ToString() => $"[{SensorId}] {Value} @ {TimestampUtc:HH:mm:ss}";
}
