
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Shared.Models;

namespace SmartX.Api.Services;

public class PredictionService
{
    private readonly RealTimeDataStore _dataStore;
    private readonly SmartXDbContext _db;

    public PredictionService(
        RealTimeDataStore dataStore,
        SmartXDbContext db)
    {
        _dataStore = dataStore;
        _db = db;
    }

    public async Task<List<AutomatedInsight>> GetInsightsAsync()
    {
        var insights = new List<AutomatedInsight>();

        var readings = _dataStore.GetRecentTimelineReadings(100);

        // Keep the existing telemetry-based insights.
        var sensorGroups = readings.GroupBy(r => r.SensorDeviceId);

        foreach (var group in sensorGroups)
        {
            var recent = group
                .OrderByDescending(r => r.TimestampUtc)
                .Take(5)
                .ToList();

            int lowMoistureCount = recent.Count(r =>
                r.Kind == TelemetryKind.FloatReading &&
                float.TryParse(
                    r.DisplayValue,
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out float value) &&
                value < 20);

            int highPowerCount = recent.Count(r =>
                r.Kind == TelemetryKind.IntReading &&
                int.TryParse(
                    r.DisplayValue,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out int value) &&
                value > 1000);

            if (lowMoistureCount >= 3)
            {
                insights.Add(new AutomatedInsight
                {
                    SensorDeviceId = group.Key,
                    Title = "Repeated Low Moisture",
                    Description =
                        $"Sensor {group.Key} recorded {lowMoistureCount} low moisture readings among its latest readings.",
                    SuggestedAction =
                        "Inspect the water supply and consider checking the pump.",
                    Severity = "Warning"
                });
            }

            if (highPowerCount >= 2)
            {
                insights.Add(new AutomatedInsight
                {
                    SensorDeviceId = group.Key,
                    Title = "Repeated High Power Consumption",
                    Description =
                        $"Sensor {group.Key} exceeded 1000 W {highPowerCount} times among its latest readings.",
                    SuggestedAction =
                        "Inspect the smart plug and connected equipment.",
                    Severity = "Critical"
                });
            }
        }

        // Learn which actions most frequently follow each alert type.
        var learnedActions = await _db.AlertActionHistories
            .AsNoTracking()
            .GroupBy(a => new
            {
                a.AlertType,
                a.SensorDeviceId,
                a.ActionType,
                a.ActionValue,
                a.CommandState
            })
            .Select(g => new
            {
                g.Key.AlertType,
                g.Key.SensorDeviceId,
                g.Key.ActionType,
                g.Key.ActionValue,
                g.Key.CommandState,
                Count = g.Count()
            })
            .OrderByDescending(g => g.Count)
            .ToListAsync();

        foreach (var action in learnedActions)
        {
            string suggestedAction;

            if (action.ActionType == "Command")
            {
                suggestedAction =
                    $"Issue the {action.ActionValue} command with state {action.CommandState}.";
            }
            else
            {
                suggestedAction =
                    $"Search for device information using '{action.ActionValue}'.";
            }

            insights.Add(new AutomatedInsight
            {
                SensorDeviceId = action.SensorDeviceId,
                Title = $"Learned Response: {action.AlertType}",
                Description =
                    $"This action was recorded {action.Count} time(s) after a {action.AlertType} alert on this sensor.",
                SuggestedAction = suggestedAction,
                Severity = action.AlertType == "HIGH_POWER"
                    ? "Critical"
                    : "Warning"
            });
        }

        return insights;
    }
}
