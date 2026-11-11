using SmartX.Shared.Collections;
using SmartX.Shared.Dto;
using SmartX.Shared.Generics;
using SmartX.Shared.Models;

namespace SmartX.Api.Services;

/// <summary>
/// In-memory ingestion pipeline: each sensor gets its own fixed-capacity
/// TelemetryRingBuffer&lt;TelemetryReadingRecord&gt; (the custom collection),
/// keeping only the most recent readings — appropriate for a
/// resource-constrained gateway that shouldn't grow memory unboundedly.
/// Registered as a singleton so state persists across requests for the
/// lifetime of the running API.
/// </summary>
public class TelemetryIngestionService
{
    private const int BufferCapacityPerSensor = 20;
    private readonly Dictionary<int, TelemetryRingBuffer<TelemetryReadingRecord>> _buffersBySensor = new();
    private readonly AlertMonitorService _alertMonitor;

    public TelemetryIngestionService(AlertMonitorService alertMonitor)
    {
        _alertMonitor = alertMonitor;
    }

    public TelemetryReadingRecord IngestReading(TelemetryReadingDto dto)
    {
        // This is the generic reconstruction point: Kind tells us which
        // TelemetryPacket<T> to build, since the wire format itself
        // carries no generic type information.
        var record = dto.Kind switch
        {
            TelemetryKind.FloatReading => BuildFloatRecord(dto),
            TelemetryKind.IntReading => BuildIntRecord(dto),
            TelemetryKind.BoolReading => BuildBoolRecord(dto),
            _ => throw new ArgumentOutOfRangeException(nameof(dto.Kind), "Unknown telemetry kind.")
        };

        if (!_buffersBySensor.TryGetValue(dto.SensorDeviceId, out var buffer))
        {
            buffer = new TelemetryRingBuffer<TelemetryReadingRecord>(BufferCapacityPerSensor);
            _buffersBySensor[dto.SensorDeviceId] = buffer;
        }

        buffer.Add(record);
        _alertMonitor.EvaluateReading(dto, record); // new: generate alert as a side effect
        return record;
    }

    private static TelemetryReadingRecord BuildFloatRecord(TelemetryReadingDto dto)
    {
        if (dto.FloatValue is null)
            throw new ArgumentException("FloatValue is required when Kind is FloatReading.");

        // Genuine TelemetryPacket<float> in use — no boxing, T is concrete.
        var packet = new TelemetryPacket<float>(dto.FloatValue.Value, dto.SensorDeviceId.ToString());

        return new TelemetryReadingRecord
        {
            SensorDeviceId = dto.SensorDeviceId,
            Kind = dto.Kind,
            DisplayValue = packet.Value.ToString("F2"),
            TimestampUtc = packet.TimestampUtc
        };
    }

    private static TelemetryReadingRecord BuildIntRecord(TelemetryReadingDto dto)
    {
        if (dto.IntValue is null)
            throw new ArgumentException("IntValue is required when Kind is IntReading.");

        var packet = new TelemetryPacket<int>(dto.IntValue.Value, dto.SensorDeviceId.ToString());

        return new TelemetryReadingRecord
        {
            SensorDeviceId = dto.SensorDeviceId,
            Kind = dto.Kind,
            DisplayValue = packet.Value.ToString(),
            TimestampUtc = packet.TimestampUtc
        };
    }

    private static TelemetryReadingRecord BuildBoolRecord(TelemetryReadingDto dto)
    {
        if (dto.BoolValue is null)
            throw new ArgumentException("BoolValue is required when Kind is BoolReading.");

        var packet = new BoolTelemetryPacket(dto.BoolValue.Value, dto.SensorDeviceId.ToString());

        return new TelemetryReadingRecord
        {
            SensorDeviceId = dto.SensorDeviceId,
            Kind = dto.Kind,
            DisplayValue = packet.Value ? "OPEN" : "CLOSED",
            TimestampUtc = packet.TimestampUtc
        };
    }

    /// <summary>
    /// Returns a sensor's reading history, oldest-to-newest — transferring
    /// out of the custom ring buffer into a standard List&lt;T&gt; for the
    /// API response (custom collection internally, List&lt;T&gt; at the boundary).
    /// </summary>
    public List<TelemetryReadingRecord> GetHistory(int sensorDeviceId)
    {
        return _buffersBySensor.TryGetValue(sensorDeviceId, out var buffer)
            ? buffer.ToList()
            : new List<TelemetryReadingRecord>();
    }
}