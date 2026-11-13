using SmartX.Shared.Models;

namespace SmartX.Shared.Trees;

/// <summary>
/// Self-balancing AVL search tree keyed by UTC timestamp.
/// Equal timestamps are stored in a bucket, so readings
/// are never overwritten.
///
/// Insert: O(log n)
/// Range retrieval: O(log n + k)
/// where k is the number of matching records.
/// </summary>
public sealed class AvlTelemetryTree
{
    private sealed class Node
    {
        public DateTime Key;
        public List<TelemetryReadingRecord> Records = new();

        public Node? Left, Right;
        public int Height = 1;

        public Node(TelemetryReadingRecord record)
        {
            Key = record.TimestampUtc;
            Records.Add(record);
        }
    }

    private Node? _root;

    public int Count { get; private set; }

    public int Height => H(_root);

    private static int H(Node? n)
        => n?.Height ?? 0;

    private static void Recalculate(Node n)
    {
        n.Height = 1 + Math.Max(H(n.Left), H(n.Right));
    }

    private static Node RotateRight(Node y)
    {
        var x = y.Left!;

        y.Left = x.Right;
        x.Right = y;

        Recalculate(y);
        Recalculate(x);

        return x;
    }

    private static Node RotateLeft(Node x)
    {
        var y = x.Right!;

        x.Right = y.Left;
        y.Left = x;

        Recalculate(x);
        Recalculate(y);

        return y;
    }

    private static Node Insert(
        Node? node,
        TelemetryReadingRecord record)
    {
        if (node is null)
            return new Node(record);

        int compare =
            record.TimestampUtc.CompareTo(node.Key);

        if (compare == 0)
        {
            node.Records.Add(record);
            return node;
        }

        if (compare < 0)
            node.Left = Insert(node.Left, record);
        else
            node.Right = Insert(node.Right, record);

        Recalculate(node);

        int balance = H(node.Left) - H(node.Right);

        // Left-heavy subtree
        if (balance > 1)
        {
            if (record.TimestampUtc > node.Left!.Key)
                node.Left = RotateLeft(node.Left);

            return RotateRight(node);
        }

        // Right-heavy subtree
        if (balance < -1)
        {
            if (record.TimestampUtc < node.Right!.Key)
                node.Right = RotateRight(node.Right);

            return RotateLeft(node);
        }

        return node;
    }

    public void Add(TelemetryReadingRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        _root = Insert(_root, record);
        Count++;
    }

    public List<TelemetryReadingRecord> Query(
        DateTime fromUtc,
        DateTime toUtc)
    {
        if (fromUtc > toUtc)
            throw new ArgumentException(
                "From must be before To.");

        var result = new List<TelemetryReadingRecord>();

        QueryNode(_root, fromUtc, toUtc, result);

        return result;
    }

    private static void QueryNode(
        Node? n,
        DateTime from,
        DateTime to,
        List<TelemetryReadingRecord> result)
    {
        if (n is null)
            return;

        if (from < n.Key)
            QueryNode(n.Left, from, to, result);

        if (n.Key >= from && n.Key <= to)
            result.AddRange(n.Records);

        if (to > n.Key)
            QueryNode(n.Right, from, to, result);
    }
}
