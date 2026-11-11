using SmartX.Api.Services;
using SmartX.Shared.Dto;
using SmartX.Shared.Generics;
using SmartX.Shared.Models;

namespace SmartX.Api.Endpoints;

public static class TelemetryEndpoints
{
    public static void MapTelemetryEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/telemetry")
            .WithTags("Telemetry")
            .RequireAuthorization();

        // POST /api/telemetry/ingest — record one reading into the sensor's ring buffer
        group.MapPost("/ingest", async (
            TelemetryReadingDto dto,
            RealTimeDataStore dataStore,
            CancellationToken cancellationToken) =>
        {
            // Place the reading into the appropriate queue.
            var item = dataStore.EnqueueTelemetry(dto);

            if (item is null)
            {
                return Results.StatusCode(503);
            }

            try
            {
                // Wait asynchronously for the worker to process the reading.
                var record = await item.Completion.Task.WaitAsync(
                    cancellationToken);

                return Results.Ok(record);
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(ex.Message);
            }
            catch (OperationCanceledException)
            {
                return Results.StatusCode(503);
            }
            catch (Exception)
            {
                return Results.Problem(
                    "Telemetry processing failed.",
                    statusCode: 500);
            }
        });


        group.MapGet("/queue/status", (RealTimeDataStore dataStore) =>
        {
            var counts = dataStore.GetQueueCounts();

            return Results.Ok(new
            {
                NormalQueueCount = counts.Normal,
                CriticalQueueCount = counts.Critical,
                TotalQueued = counts.Normal + counts.Critical
            });
        });



        // GET /api/telemetry/{sensorDeviceId}/history — most recent readings, oldest-to-newest
        group.MapGet("/{sensorDeviceId:int}/history", (int sensorDeviceId, TelemetryIngestionService ingestion) =>
        {
            return Results.Ok(ingestion.GetHistory(sensorDeviceId));
        });

        // POST /api/telemetry/aggregate — demonstrates TelemetryPacket<float> operator overloading directly
        group.MapPost("/aggregate", (AggregateRequestDto dto) =>
        {
            var packetA = new TelemetryPacket<float>(dto.ValueA, dto.SensorAId.ToString());
            var packetB = new TelemetryPacket<float>(dto.ValueB, dto.SensorBId.ToString());

            var sum = packetA + packetB;          // operator+ overload
            var delta = packetA - packetB;        // operator- overload
            bool aExceedsB = packetA > packetB;    // operator> overload

            return Results.Ok(new AggregateResultDto
            {
                Sum = sum.Value,
                Delta = delta.Value,
                SensorAExceedsSensorB = aExceedsB,
                CombinedSensorId = sum.SensorId
            });
        });

        // GET /api/telemetry/{sensorDeviceId}/timeline
        group.MapGet("/{sensorDeviceId:int}/timeline", (
            int sensorDeviceId,
            RealTimeDataStore dataStore) =>
        {
            return Results.Ok(
                dataStore.GetSensorTimeline(sensorDeviceId));
        });

        group.MapGet("/queue/history", (RealTimeDataStore dataStore) =>
        {
            return Results.Ok(dataStore.GetProcessingHistory());
        });


        group.MapGet("/queue/demo", () =>
        {
            // Separate test store, so real telemetry is not affected.
            var demoStore = new RealTimeDataStore();

            // Two normal readings arrive first.
            demoStore.EnqueueTelemetry(new TelemetryReadingDto
            {
                SensorDeviceId = 1,
                Kind = TelemetryKind.IntReading,
                IntValue = 450
            });

            demoStore.EnqueueTelemetry(new TelemetryReadingDto
            {
                SensorDeviceId = 2,
                Kind = TelemetryKind.IntReading,
                IntValue = 600
            });

            // Critical reading arrives last.
            demoStore.EnqueueTelemetry(new TelemetryReadingDto
            {
                SensorDeviceId = 3,
                Kind = TelemetryKind.IntReading,
                IntValue = 1500
            });

            // Process the queued readings in priority order.
            var processingOrder = new List<object>();
            var processedSensorIds = new List<int>();

            for (int i = 0; i < 3; i++)
            {
                var item = demoStore.DequeueNext();

                if (item is null)
                    break;
                processedSensorIds.Add(item.Reading.SensorDeviceId);

                processingOrder.Add(new
                {
                    Position = i + 1,
                    SensorId = item.Reading.SensorDeviceId,
                    Value = item.Reading.IntValue,
                    Priority = demoStore.IsCriticalReading(item.Reading)
                        ? "CRITICAL"
                        : "NORMAL"
                });
            }

            return Results.Ok(new
            {
                Description = "Controlled priority queue demonstration",
                ArrivalOrder = new[] { 1, 2, 3 },
                ProcessingOrder = processingOrder,
                ExpectedOrder = new[] { 3, 1, 2 },
                Passed = processedSensorIds.SequenceEqual( new[] { 3, 1, 2 })
            });
        });


    }
}