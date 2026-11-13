namespace SmartX.Shared.Graphs;

// Represents a sensor or central gateway.
public sealed record MeshVertex(
    int Id,
    string Label,
    string MacAddress,
    bool Online,
    bool IsGateway = false);

// Represents a weighted wireless connection.
public sealed record MeshEdge(
    int From,
    int To,
    double Weight);

// Information displayed by the network dashboard.
public sealed record MeshSnapshot(
    List<MeshVertex> Nodes,
    List<MeshEdge> Edges,
    List<int> ReachableIds,
    List<MeshEdge> MinimumSpanningTree,
    double TotalMstWeight,
    bool AllOnlineNodesConnected);

// Result of routing a sensor to the gateway.
public sealed record MeshRoute(
    List<int> NodeIds,
    double TotalWeight,
    bool Reachable);

/// <summary>
/// Undirected, weighted adjacency-list graph.
///
/// BFS identifies connected devices.
/// Prim calculates the minimum spanning tree.
/// Dijkstra calculates the lowest-cost sensor route.
/// </summary>
public sealed class MeshGraph
{
    private readonly Dictionary<int, MeshVertex> _nodes = new();

    private readonly Dictionary<int, Dictionary<int, double>>
        _links = new();

    // Add or update a mesh sensor.
    public void AddNode(MeshVertex node)
    {
        _nodes[node.Id] = node;
        _links.TryAdd(node.Id, new Dictionary<int, double>());
    }

    // Add a two-way wireless connection.
    public void AddEdge(int from, int to, double weight)
    {
        if (from == to ||
            !_nodes.ContainsKey(from) ||
            !_nodes.ContainsKey(to) ||
            !double.IsFinite(weight) ||
            weight <= 0)
        {
            throw new ArgumentException(
                "Connections require two different sensors " +
                "and a positive finite weight.");
        }

        _links[from][to] = weight;
        _links[to][from] = weight;
    }

    // Return only currently available neighbours.
    private IEnumerable<(int Id, double Cost)> Neighbours(int id)
    {
        return _links[id]
            .Where(x => _nodes[x.Key].Online)
            .OrderBy(x => x.Key)
            .Select(x => (x.Key, x.Value));
    }

    // Breadth-First Search: O(V + E).
    public List<int> Bfs(int start)
    {
        var result = new List<int>();

        if (!_nodes.TryGetValue(start, out var node) ||
            !node.Online)
        {
            return result;
        }

        var visited = new HashSet<int> { start };
        var queue = new Queue<int>();

        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            result.Add(current);

            foreach (var (next, _) in Neighbours(current))
            {
                if (visited.Add(next))
                    queue.Enqueue(next);
            }
        }

        return result;
    }

    // Prim's algorithm: minimum spanning tree.
    public List<MeshEdge> Prim(int gateway = 0)
    {
        var result = new List<MeshEdge>();

        if (!_nodes.TryGetValue(gateway, out var node) ||
            !node.Online)
        {
            return result;
        }

        var visited = new HashSet<int> { gateway };

        var queue =
            new PriorityQueue<MeshEdge, double>();

        void AddFrontier(int id)
        {
            foreach (var (next, cost) in Neighbours(id))
            {
                if (!visited.Contains(next))
                {
                    queue.Enqueue(
                        new MeshEdge(id, next, cost),
                        cost);
                }
            }
        }

        AddFrontier(gateway);

        while (queue.TryDequeue(out var edge, out _))
        {
            if (!visited.Add(edge.To))
                continue;

            result.Add(edge);
            AddFrontier(edge.To);
        }

        return result;
    }

    // Dijkstra: lowest-cost path to the gateway.
    public MeshRoute Dijkstra(
        int start,
        int target = 0)
    {
        if (!_nodes.TryGetValue(start, out var source) ||
            !source.Online ||
            !_nodes.TryGetValue(target, out var destination) ||
            !destination.Online)
        {
            return new MeshRoute(
                new List<int>(), 0, false);
        }

        var distances = new Dictionary<int, double>
        {
            [start] = 0
        };

        var previous = new Dictionary<int, int>();

        var queue = new PriorityQueue<int, double>();
        queue.Enqueue(start, 0);

        while (queue.TryDequeue(
            out int current,
            out double priority))
        {
            if (priority > distances[current])
                continue;

            if (current == target)
                break;

            foreach (var (next, weight) in Neighbours(current))
            {
                double candidate = priority + weight;

                if (distances.TryGetValue(
                    next, out double existing) &&
                    candidate >= existing)
                {
                    continue;
                }

                distances[next] = candidate;
                previous[next] = current;

                queue.Enqueue(next, candidate);
            }
        }

        if (!distances.ContainsKey(target))
        {
            return new MeshRoute(
                new List<int>(), 0, false);
        }

        var path = new List<int> { target };

        while (path[^1] != start)
        {
            path.Add(previous[path[^1]]);
        }

        path.Reverse();

        return new MeshRoute(
            path,
            distances[target],
            true);
    }

    // Build a snapshot for the topology dashboard.
    public MeshSnapshot Snapshot(int gateway = 0)
    {
        var edges = _links
            .SelectMany(pair =>
                pair.Value
                    .Where(x => pair.Key < x.Key)
                    .Select(x => new MeshEdge(
                        pair.Key,
                        x.Key,
                        x.Value)))
            .ToList();

        var reachable = Bfs(gateway);
        var mst = Prim(gateway);

        bool allConnected = _nodes.Values
            .Where(node => node.Online)
            .All(node => reachable.Contains(node.Id));

        return new MeshSnapshot(
            _nodes.Values.OrderBy(n => n.Id).ToList(),
            edges,
            reachable,
            mst,
            mst.Sum(edge => edge.Weight),
            allConnected);
    }
}
