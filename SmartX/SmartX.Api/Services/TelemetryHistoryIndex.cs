using System.Text.Json;
using SmartX.Shared.Models;
using SmartX.Shared.Trees;

namespace SmartX.Api.Services;

/// <summary>
/// Maintains a separate AVL telemetry tree for each sensor.
/// Stores readings on disk so that historical data survives
/// an API restart.
/// </summary>
public sealed class TelemetryHistoryIndex
{
    private readonly object _gate = new();

    private readonly Dictionary<int, AvlTelemetryTree> _trees = new();

    private readonly string _path;

    public TelemetryHistoryIndex(IWebHostEnvironment env)
    {
        var directory = Path.Combine(
            env.ContentRootPath,
            "App_Data");

        Directory.CreateDirectory(directory);

        _path = Path.Combine(
            directory,
            "telemetry-history.jsonl");

        if (!File.Exists(_path))
            return;

        foreach (var line in File.ReadLines(_path))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            try
            {
                var record =
                    JsonSerializer.Deserialize<TelemetryReadingRecord>(line);

                if (record != null)
                    Index(record);
            }
            catch (JsonException)
            {
                // Skip malformed records while loading history.
            }
        }
    }

    private void Index(TelemetryReadingRecord record)
    {
        if (!_trees.TryGetValue(
            record.SensorDeviceId,
            out var tree))
        {
            tree = new AvlTelemetryTree();

            _trees[record.SensorDeviceId] = tree;
        }

        tree.Add(record);
    }

    public void Add(TelemetryReadingRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        lock (_gate)
        {
            File.AppendAllText(
                _path,
                JsonSerializer.Serialize(record)
                    + Environment.NewLine);

            Index(record);
        }
    }

    public List<TelemetryReadingRecord> Range(
        int sensorId,
        DateTime fromUtc,
        DateTime toUtc)
    {
        lock (_gate)
        {
            return _trees.TryGetValue(sensorId, out var tree)
                ? tree.Query(fromUtc, toUtc)
                : new List<TelemetryReadingRecord>();
        }
    }

    public (int Count, int Height) Stats(int sensorId)
    {
        lock (_gate)
        {
            return _trees.TryGetValue(sensorId, out var tree)
                ? (tree.Count, tree.Height)
                : (0, 0);
        }
    }
}
