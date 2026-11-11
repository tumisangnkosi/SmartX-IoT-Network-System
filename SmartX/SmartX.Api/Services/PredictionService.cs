using System.Globalization;
using SmartX.Shared.Models;

namespace SmartX.Api.Services;

public class PredictionService
{
    private readonly RealTimeDataStore _dataStore;

    public PredictionService(RealTimeDataStore dataStore)
    {
        _dataStore = dataStore;
    }

    public List<AutomatedInsight> GetInsights()
    {
        var insights = new List<AutomatedInsight>();

        var readings = _dataStore.GetRecentTimelineReadings(100);
        var searches = _dataStore.GetSearchHistory();
        var commands = _dataStore.GetCommandHistory();

        // Group readings by sensor.
        var sensorGroups = readings.GroupBy(r => r.SensorDeviceId);

        foreach (var group in sensorGroups)
        {
            var recent = group.OrderByDescending(r => r.TimestampUtc)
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
                    SuggestedAction = "Inspect the water supply and consider checking the pump.",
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
                    SuggestedAction = "Inspect the smart plug and connected equipment.",
                    Severity = "Critical"
                });
            }
        }

        // Identify frequently searched-for devices.
        var frequentSearches = searches
            .GroupBy(s => s.SearchTerm.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() >= 3);

        foreach (var searchGroup in frequentSearches)
        {
            var searchTerm = searchGroup.Key;

            var matchingDevice = _dataStore.GetRegisteredDevices()
                .FirstOrDefault(d =>
                    d.MacAddress.Contains(
                        searchTerm,
                        StringComparison.OrdinalIgnoreCase));

            if (matchingDevice is null)
                continue;

            int commandCount = commands.Count(c =>
                c.SensorDeviceId == matchingDevice.Id);

            if (commandCount > 0)
            {
                insights.Add(new AutomatedInsight
                {
                    SensorDeviceId = matchingDevice.Id,
                    Title = "Frequently Accessed Device",
                    Description =
                        $"Device {matchingDevice.MacAddress} was searched for {searchGroup.Count()} times and has {commandCount} recorded manual commands.",
                    SuggestedAction =
                        "Review the device's recent commands and current condition.",
                    Severity = "Info"
                });
            }
        }

        return insights
            .OrderByDescending(i => i.Severity == "Critical")
            .ThenByDescending(i => i.Severity == "Warning")
            .ToList();
    }
}
