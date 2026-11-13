using SmartX.Shared.Graphs;
using SmartX.Shared.Models;

namespace SmartX.Api.Services;

/// <summary>
/// Builds a simulated IoT mesh network from sensors
/// already registered in Smart-X.
///
/// The graph supports device failures, link weights,
/// BFS connectivity, Prim's MST and Dijkstra routing.
/// </summary>
public sealed class MeshNetworkService
{
    private readonly object _gate = new();

    // Stores sensors deliberately taken offline.
    private readonly HashSet<int> _offline = new();

    // Stores manually configured connection costs.
    private readonly Dictionary<(int, int), double>
        _linkOverrides = new();

    /// <summary>
    /// Simulate a sensor coming online or going offline.
    /// </summary>
    public bool SetOnline(int sensorId, bool online)
    {
        if (sensorId <= 0)
            return false;

        lock (_gate)
        {
            if (online)
                _offline.Remove(sensorId);
            else
                _offline.Add(sensorId);

            return true;
        }
    }

    /// <summary>
    /// Update the simulated cost of a wireless link.
    /// Gateway ID is 0.
    /// </summary>
    public bool SetLink(
        int from,
        int to,
        double cost,
        IReadOnlyList<SensorDevice> sensors)
    {
        if (from == to ||
            from < 0 ||
            to < 0 ||
            !double.IsFinite(cost) ||
            cost <= 0)
        {
            return false;
        }

        bool fromExists = from == 0 ||
            sensors.Any(s => s.Id == from);

        bool toExists = to == 0 ||
            sensors.Any(s => s.Id == to);

        if (!fromExists || !toExists)
            return false;

        lock (_gate)
        {
            var key = (
                Math.Min(from, to),
                Math.Max(from, to));

            _linkOverrides[key] = cost;

            return true;
        }
    }

    /// <summary>
    /// Generate a simulated mesh graph.
    /// Registered sensors become graph vertices.
    /// </summary>
    private MeshGraph Build(
        IReadOnlyList<SensorDevice> sensors)
    {
        var graph = new MeshGraph();

        // Central gateway
        graph.AddNode(
            new MeshVertex(
                0,
                "Central Gateway",
                "GATEWAY",
                true,
                true));

        var sorted = sensors
            .OrderBy(s => s.Id)
            .ToList();

        // Add registered ESP32 sensors.
        foreach (var sensor in sorted)
        {
            graph.AddNode(
                new MeshVertex(
                    sensor.Id,
                    $"Sensor {sensor.Id}",
                    sensor.MacAddress,
                    !_offline.Contains(sensor.Id)));
        }

        // Connect first sensors directly to gateway.
        if (sorted.Count > 0)
        {
            graph.AddEdge(
                0,
                sorted[0].Id,
                1);
        }

        if (sorted.Count > 1)
        {
            graph.AddEdge(
                0,
                sorted[1].Id,
                2);
        }

        // Connect neighbouring sensors.
        for (int i = 1; i < sorted.Count; i++)
        {
            graph.AddEdge(
                sorted[i - 1].Id,
                sorted[i].Id,
                1 + (i % 3));
        }

        // Add alternative wireless paths.
        for (int i = 2; i < sorted.Count; i++)
        {
            graph.AddEdge(
                sorted[i - 2].Id,
                sorted[i].Id,
                2 + (i % 4));
        }

        // Apply configured link costs.
        foreach (var (link, cost) in _linkOverrides)
        {
            if ((link.Item1 == 0 ||
                 sorted.Any(s => s.Id == link.Item1)) &&
                (link.Item2 == 0 ||
                 sorted.Any(s => s.Id == link.Item2)))
            {
                graph.AddEdge(
                    link.Item1,
                    link.Item2,
                    cost);
            }
        }

        return graph;
    }

    /// <summary>
    /// Returns graph data, reachable sensors and MST.
    /// </summary>
    public MeshSnapshot GetSnapshot(
        IReadOnlyList<SensorDevice> sensors)
    {
        lock (_gate)
        {
            return Build(sensors).Snapshot();
        }
    }

    /// <summary>
    /// Finds the lowest-cost sensor-to-gateway route.
    /// </summary>
    public MeshRoute GetRoute(
        IReadOnlyList<SensorDevice> sensors,
        int sensorId)
    {
        lock (_gate)
        {
            return Build(sensors).Dijkstra(sensorId);
        }
    }
}
