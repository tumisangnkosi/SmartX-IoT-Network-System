using SmartX.Shared.Dto;
using SmartX.Shared.Models;

namespace SmartX.Api.Services;

// Tracks an individual reading and its processing result.
public class QueuedTelemetryItem
{
    public TelemetryReadingDto Reading { get; }

    public TaskCompletionSource<TelemetryReadingRecord> Completion { get; }
        = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public QueuedTelemetryItem(TelemetryReadingDto reading)
    {
        Reading = reading;
    }
}

public class RealTimeDataStore
{
    private readonly object _lock = new();

    // Fast lookup of registered IoT devices by MAC address.
    private readonly Dictionary<string, SensorDevice> DeviceRegistry =
        new(StringComparer.OrdinalIgnoreCase);

    // Stores telemetry records in chronological order.
    // Multiple readings can share the same timestamp.
    private readonly SortedDictionary<DateTime, List<TelemetryReadingRecord>>
        SensorTimeline = new();

    private const int MaxTimelineReadings = 1000;
    private int _timelineReadingCount = 0;


    // Stores commands so the latest one can be undone first (LIFO).
    private readonly Stack<DeviceCommand> CommandUndoStack = new();

    // Stores the latest simulated state of each device.
    private readonly Dictionary<int, string> DeviceStates = new();

    // Stores command history, including undone commands.
    private readonly List<DeviceCommand> CommandHistory = new();

    private const int MaxQueueSize = 1000;

    // FIFO queue for normal readings
    private readonly Queue<QueuedTelemetryItem> TelemetryQueue = new();

    // Priority queue for critical readings
    private readonly PriorityQueue<QueuedTelemetryItem, int> CriticalAlertQueue = new();


    // Tracks currently active, unique sensor errors.
    private readonly HashSet<string> ActiveErrorStates = new();

    // Tracks unique disconnected devices.
    private readonly HashSet<int> DisconnectedNodes = new();


    private readonly List<string> ProcessingHistory = new();
    private const int MaxProcessingHistory = 100;

    public void RecordProcessing(
        int sensorId,
        bool isCritical)
    {
        lock (_lock)
        {
            string priority = isCritical ? "CRITICAL" : "NORMAL";

            ProcessingHistory.Add(
                $"{DateTime.UtcNow:HH:mm:ss.fff} | " +
                $"Sensor {sensorId} | {priority}");

            if (ProcessingHistory.Count > MaxProcessingHistory)
                ProcessingHistory.RemoveAt(0);
        }
    }

    public List<string> GetProcessingHistory()
    {
        lock (_lock)
        {
            return ProcessingHistory.ToList();
        }
    }

    public bool IsCriticalReading(TelemetryReadingDto reading)
    {
        return reading.Kind == TelemetryKind.IntReading
            && reading.IntValue.HasValue
            && reading.IntValue.Value > 1000;
    }


    // Returns true only when an error becomes active for the first time.
    public bool RegisterActiveError(int sensorId, string errorType)
    {
        string key = $"{sensorId}:{errorType}";

        lock (_lock)
        {
            return ActiveErrorStates.Add(key);
        }
    }

    // Clears an active error when the sensor recovers.
    public bool ClearActiveError(int sensorId, string errorType)
    {
        string key = $"{sensorId}:{errorType}";

        lock (_lock)
        {
            return ActiveErrorStates.Remove(key);
        }
    }

    // Adds a disconnected device only once.
    public bool MarkDisconnected(int sensorId)
    {
        lock (_lock)
        {
            return DisconnectedNodes.Add(sensorId);
        }
    }

    // Clears the disconnected state after reconnection.
    public bool MarkConnected(int sensorId)
    {
        lock (_lock)
        {
            return DisconnectedNodes.Remove(sensorId);
        }
    }

    public List<int> GetDisconnectedNodes()
    {
        lock (_lock)
        {
            return DisconnectedNodes.OrderBy(id => id).ToList();
        }
    }

    public List<string> GetActiveErrors()
    {
        lock (_lock)
        {
            return ActiveErrorStates.OrderBy(e => e).ToList();
        }
    }


    // Add an incoming reading to the correct queue.
    public QueuedTelemetryItem? EnqueueTelemetry(TelemetryReadingDto reading)
    {
        lock (_lock)
        {
            if (TelemetryQueue.Count + CriticalAlertQueue.Count >= MaxQueueSize)
                return null;

            var item = new QueuedTelemetryItem(reading);

            if (IsCritical(reading))
            {
                CriticalAlertQueue.Enqueue(item, 0);
            }
            else
            {
                TelemetryQueue.Enqueue(item);
            }

            return item;
        }
    }

    // Critical readings are processed before waiting normal readings.
    public QueuedTelemetryItem? DequeueNext()
    {
        lock (_lock)
        {
            if (CriticalAlertQueue.Count > 0)
                return CriticalAlertQueue.Dequeue();

            if (TelemetryQueue.Count > 0)
                return TelemetryQueue.Dequeue();

            return null;
        }
    }

    private static bool IsCritical(TelemetryReadingDto reading)
    {
        return reading.Kind == TelemetryKind.IntReading
            && reading.IntValue.HasValue
            && reading.IntValue.Value > 1000;
    }

    public (int Normal, int Critical) GetQueueCounts()
    {
        lock (_lock)
        {
            return (TelemetryQueue.Count, CriticalAlertQueue.Count);
        }
    }

    // Send a simulated manual override command.
    public DeviceCommand IssueCommand(
        int sensorDeviceId,
        string commandType,
        string newState)
    {
        if (sensorDeviceId <= 0)
            throw new ArgumentException("Invalid device ID.");

        if (string.IsNullOrWhiteSpace(commandType))
            throw new ArgumentException("Command type is required.");

        newState = newState.Trim().ToUpperInvariant();

        if (newState != "ON" && newState != "OFF")
            throw new ArgumentException("State must be ON or OFF.");

        lock (_lock)
        {
            string previousState = DeviceStates.TryGetValue(
                sensorDeviceId, out var state)
                ? state
                : "OFF";

            var command = new DeviceCommand
            {
                SensorDeviceId = sensorDeviceId,
                CommandType = commandType,
                PreviousState = previousState,
                NewState = newState
            };

            DeviceStates[sensorDeviceId] = newState;
            CommandUndoStack.Push(command);
            CommandHistory.Add(command);

            return command;
        }
    }

    // Undo the most recent command.
    public DeviceCommand? UndoLastCommand()
    {
        lock (_lock)
        {
            if (CommandUndoStack.Count == 0)
                return null;

            var command = CommandUndoStack.Pop();

            DeviceStates[command.SensorDeviceId] =
                command.PreviousState;

            command.IsUndone = true;

            return command;
        }
    }

    // Return command history, newest first.
    public List<DeviceCommand> GetCommandHistory()
    {
        lock (_lock)
        {
            return CommandHistory
                .OrderByDescending(c => c.TimestampUtc)
                .Select(c => new DeviceCommand
                {
                    Id = c.Id,
                    SensorDeviceId = c.SensorDeviceId,
                    CommandType = c.CommandType,
                    PreviousState = c.PreviousState,
                    NewState = c.NewState,
                    TimestampUtc = c.TimestampUtc,
                    IsUndone = c.IsUndone
                })
                .ToList();
        }
    }


    // Add or update a registered device.
    public void RegisterDevice(SensorDevice device)
    {
        if (device is null ||
            string.IsNullOrWhiteSpace(device.MacAddress))
        {
            throw new ArgumentException("A valid device is required.");
        }

        lock (_lock)
        {
            DeviceRegistry[device.MacAddress.Trim()] = device;
        }
    }

    // Find a registered device using its MAC address.
    public SensorDevice? FindDevice(string macAddress)
    {
        if (string.IsNullOrWhiteSpace(macAddress))
            return null;

        lock (_lock)
        {
            return DeviceRegistry.TryGetValue(
                macAddress.Trim(), out var device)
                ? device
                : null;
        }
    }

    // Return all devices currently held in memory.
    public List<SensorDevice> GetRegisteredDevices()
    {
        lock (_lock)
        {
            return DeviceRegistry.Values.ToList();
        }
    }

    // Return the number of cached devices.
    public int GetDeviceCount()
    {
        lock (_lock)
        {
            return DeviceRegistry.Count;
        }
    }

    // Store a processed telemetry reading in chronological order.
    public void AddTimelineReading(TelemetryReadingRecord record)
    {
        lock (_lock)
        {
            if (!SensorTimeline.TryGetValue(
                record.TimestampUtc, out var readings))
            {
                readings = new List<TelemetryReadingRecord>();
                SensorTimeline[record.TimestampUtc] = readings;
            }

            readings.Add(record);
            _timelineReadingCount++;

            // Prevent unbounded memory usage.
            while (_timelineReadingCount > MaxTimelineReadings)
            {
                var oldest = SensorTimeline.First();
                oldest.Value.RemoveAt(0);
                _timelineReadingCount--;

                if (oldest.Value.Count == 0)
                    SensorTimeline.Remove(oldest.Key);
            }
        }
    }

    // Retrieve a sensor's timeline, oldest to newest.
    public List<TelemetryReadingRecord> GetSensorTimeline(
        int sensorDeviceId)
    {
        lock (_lock)
        {
            return SensorTimeline.Values
                .SelectMany(readings => readings)
                .Where(record =>
                    record.SensorDeviceId == sensorDeviceId)
                .ToList();
        }
    }

    // Records searches performed by operators.
    private readonly List<DeviceSearchRecord> SearchHistory = new();

    // Maximum number of searches retained in memory.
    private const int MaxSearchHistory = 500;

    // Record a search.
    public void RecordSearch(string searchTerm)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return;

        lock (_lock)
        {
            SearchHistory.Add(new DeviceSearchRecord
            {
                SearchTerm = searchTerm.Trim()
            });

            if (SearchHistory.Count > MaxSearchHistory)
                SearchHistory.RemoveAt(0);
        }
    }

    // Return search history, newest first.
    public List<DeviceSearchRecord> GetSearchHistory()
    {
        lock (_lock)
        {
            return SearchHistory
                .OrderByDescending(s => s.TimestampUtc)
                .ToList();
        }
    }

    // Retrieve recent telemetry readings across all sensors.
    public List<TelemetryReadingRecord> GetRecentTimelineReadings(
        int maxCount = 100)
    {
        lock (_lock)
        {
            return SensorTimeline.Values
                .SelectMany(readings => readings)
                .TakeLast(Math.Clamp(maxCount, 1, 1000))
                .ToList();
        }
    }



}
