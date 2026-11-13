using SmartX.Shared.Dto;
using SmartX.Shared.Models;

namespace SmartX.Api.Services;

/// <summary>
/// Watches ingested telemetry for threshold breaches and notable state
/// changes, and records them as alerts.
/// </summary>
public class AlertMonitorService
{
    private const float LowMoistureThreshold = 20f;
    private const float HighMoistureThreshold = 90f;
    private const int HighWattageThreshold = 1000;

    private readonly List<AlertDto> _alerts = new();
    private int _nextId = 1;
    private readonly HashSet<string> _activeErrors = new();
    private readonly object _alertLock = new();

    public void EvaluateReading(
        TelemetryReadingDto reading,
        TelemetryReadingRecord record)
    {
        switch (reading.Kind)
        {
            case TelemetryKind.FloatReading when reading.FloatValue is { } value:
                EvaluateFloat(reading.SensorDeviceId, value, record.TimestampUtc);
                break;

            case TelemetryKind.IntReading when reading.IntValue is { } value:
                EvaluateInt(reading.SensorDeviceId, value, record.TimestampUtc);
                break;

            case TelemetryKind.BoolReading when reading.BoolValue is { } value:
                EvaluateBool(reading.SensorDeviceId, value, record.TimestampUtc);
                break;
        }
    }

    private void EvaluateFloat(int sensorId, float value, DateTime timestamp)
    {
        if (value < LowMoistureThreshold)
        {
            ClearError(sensorId, "HIGH_MOISTURE");

            AddUniqueAlert(
                sensorId,
                "LOW_MOISTURE",
                AlertSeverity.Warning,
                $"Sensor {sensorId}: low moisture reading ({value:F1}).",
                timestamp);
        }
        else if (value > HighMoistureThreshold)
        {
            ClearError(sensorId, "LOW_MOISTURE");

            AddUniqueAlert(
                sensorId,
                "HIGH_MOISTURE",
                AlertSeverity.Warning,
                $"Sensor {sensorId}: high moisture reading ({value:F1}).",
                timestamp);
        }
        else
        {
            ClearError(sensorId, "LOW_MOISTURE");
            ClearError(sensorId, "HIGH_MOISTURE");

            AddAlert(
                sensorId,
                "NORMAL_MOISTURE",
                AlertSeverity.Info,
                $"Sensor {sensorId}: reading nominal ({value:F1}).",
                timestamp);
        }
    }

    private void EvaluateInt(int sensorId, int value, DateTime timestamp)
    {
        if (value > HighWattageThreshold)
        {
            AddUniqueAlert(
                sensorId,
                "HIGH_POWER",
                AlertSeverity.Critical,
                $"Sensor {sensorId}: power draw of {value}W exceeds safe threshold ({HighWattageThreshold}W).",
                timestamp);
        }
        else
        {
            ClearError(sensorId, "HIGH_POWER");

            AddAlert(
                sensorId,
                "NORMAL_POWER",
                AlertSeverity.Info,
                $"Sensor {sensorId}: power draw nominal ({value}W).",
                timestamp);
        }
    }

    private void EvaluateBool(int sensorId, bool isOpen, DateTime timestamp)
    {
        AddAlert(
            sensorId,
            "VALVE_STATE_CHANGE",
            AlertSeverity.Info,
            $"Sensor {sensorId}: valve state changed to {(isOpen ? "OPEN" : "CLOSED")}.",
            timestamp);
    }

    private void AddUniqueAlert(
        int sensorId,
        string errorType,
        AlertSeverity severity,
        string message,
        DateTime timestamp)
    {
        string key = $"{sensorId}:{errorType}";

        lock (_alertLock)
        {
            if (!_activeErrors.Add(key))
                return;

            AddAlert(
                sensorId,
                errorType,
                severity,
                message,
                timestamp);
        }
    }

    private void ClearError(int sensorId, string errorType)
    {
        lock (_alertLock)
        {
            _activeErrors.Remove($"{sensorId}:{errorType}");
        }
    }

    private void AddAlert(
        int sensorId,
        string alertType,
        AlertSeverity severity,
        string message,
        DateTime timestamp)
    {
        lock (_alertLock)
        {
            _alerts.Add(new AlertDto
            {
                Id = _nextId++,
                CorrelationId = Guid.NewGuid(),
                AlertType = alertType,
                SensorDeviceId = sensorId,
                Severity = severity,
                Message = message,
                TimestampUtc = timestamp
            });
        }
    }

    /// <summary>
    /// Finds an alert using its unique correlation ID.
    /// </summary>
    public AlertDto? GetAlertByCorrelationId(Guid correlationId)
    {
        lock (_alertLock)
        {
            return _alerts.FirstOrDefault(
                a => a.CorrelationId == correlationId);
        }
    }


    /// <summary>
    /// Returns the most recent alerts, newest first.
    /// </summary>
    public List<AlertDto> GetRecentAlerts(int maxCount = 50)
    {
        lock (_alertLock)
        {
            return _alerts
                .OrderByDescending(a => a.TimestampUtc)
                .Take(maxCount)
                .ToList();
        }
    }
}
