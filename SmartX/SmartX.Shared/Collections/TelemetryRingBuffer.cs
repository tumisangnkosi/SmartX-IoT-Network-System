using System;
using System.Collections;


namespace SmartX.Shared.Collections;

/// <summary>
/// Fixed-capacity circular buffer holding the most recent N telemetry
/// readings for a sensor. When full, the oldest reading is silently
/// overwritten by the newest — appropriate for a resource-constrained
/// IoT gateway that should not grow memory unboundedly as a stream
/// of readings arrives continuously.
///
/// This is a custom collection (not List&lt;T&gt;) implementing
/// IEnumerable&lt;T&gt; so it still supports foreach and LINQ.
/// </summary>
/// <typeparam name="T">The reading type stored, e.g. TelemetryPacket&lt;float&gt;.</typeparam>
public class TelemetryRingBuffer<T> : IEnumerable<T>
{
    private readonly T[] _buffer;
    private int _start;   // index of the oldest element
    private int _count;   // how many slots are currently in use

    public int Capacity { get; }
    public int Count => _count;
    public bool IsFull => _count == Capacity;

    public TelemetryRingBuffer(int capacity)
    {
        if (capacity <= 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be greater than zero.");

        Capacity = capacity;
        _buffer = new T[capacity];
        _start = 0;
        _count = 0;
    }

    /// <summary>
    /// Adds a new reading. If the buffer is full, the oldest reading
    /// is overwritten (classic ring buffer / circular queue behaviour).
    /// </summary>
    public void Add(T item)
    {
        int writeIndex = (_start + _count) % Capacity;
        _buffer[writeIndex] = item;

        if (_count < Capacity)
        {
            _count++;
        }
        else
        {
            // Buffer was already full — the write above overwrote the
            // oldest slot, so advance start to the new oldest element.
            _start = (_start + 1) % Capacity;
        }
    }

    /// <summary>
    /// Returns the most recently added reading, or default if empty.
    /// </summary>
    public T? Latest()
    {
        if (_count == 0) return default;
        int lastIndex = (_start + _count - 1) % Capacity;
        return _buffer[lastIndex];
    }

    public IEnumerator<T> GetEnumerator()
    {
        // Yields oldest-to-newest, walking the circular buffer in order.
        for (int i = 0; i < _count; i++)
        {
            yield return _buffer[(_start + i) % Capacity];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
