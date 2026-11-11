using Microsoft.Extensions.Hosting;

namespace SmartX.Api.Services;

public class TelemetryQueueProcessor : BackgroundService
{
    private readonly RealTimeDataStore _dataStore;
    private readonly TelemetryIngestionService _ingestion;
    private readonly ILogger<TelemetryQueueProcessor> _logger;

    public TelemetryQueueProcessor(
        RealTimeDataStore dataStore,
        TelemetryIngestionService ingestion,
        ILogger<TelemetryQueueProcessor> logger)
    {
        _dataStore = dataStore;
        _ingestion = ingestion;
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
                    var record = _ingestion.IngestReading(item.Reading);

                    // Record the processed telemetry in chronological order.
                    _dataStore.AddTimelineReading(record);

                    // Record the actual processing order.
                    _dataStore.RecordProcessing(
                        item.Reading.SensorDeviceId,
                        _dataStore.IsCriticalReading(item.Reading));

                    item.Completion.TrySetResult(record);
                }
                catch (ArgumentException ex)
                {
                    _logger.LogWarning(
                        ex, "Invalid telemetry reading.");

                    item.Completion.TrySetException(ex);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex, "Telemetry processing failed.");

                    item.Completion.TrySetException(ex);
                }
            }
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown
        }
    }
}
