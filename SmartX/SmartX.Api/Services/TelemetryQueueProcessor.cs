
using Microsoft.Extensions.Hosting;

namespace SmartX.Api.Services;

public class TelemetryQueueProcessor : BackgroundService
{
    private readonly RealTimeDataStore _dataStore;
    private readonly TelemetryIngestionService _ingestion;
    private readonly TelemetryHistoryIndex _history;
    private readonly ILogger<TelemetryQueueProcessor> _logger;

    public TelemetryQueueProcessor(
        RealTimeDataStore dataStore,
        TelemetryIngestionService ingestion,
        TelemetryHistoryIndex history,
        ILogger<TelemetryQueueProcessor> logger)
    {
        _dataStore = dataStore;
        _ingestion = ingestion;
        _history = history;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var item = _dataStore.DequeueNext();

                if (item is null)
                {
                    await Task.Delay(100, stoppingToken);
                    continue;
                }

                try
                {
                    var record =
                        _ingestion.IngestReading(item.Reading);

                    // Maintain the existing telemetry timeline.
                    _dataStore.AddTimelineReading(record);

                    // Add telemetry to persistent AVL history.
                    _history.Add(record);

                    // Preserve the existing processing-order tracking.
                    _dataStore.RecordProcessing(
                        item.Reading.SensorDeviceId,
                        _dataStore.IsCriticalReading(item.Reading));

                    item.Completion.TrySetResult(record);
                }
                catch (ArgumentException ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Invalid telemetry reading.");

                    item.Completion.TrySetException(ex);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Telemetry processing failed.");

                    item.Completion.TrySetException(ex);
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }
}
