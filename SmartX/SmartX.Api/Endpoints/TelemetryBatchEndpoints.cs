using SmartX.Shared.Collections;
using SmartX.Shared.Dto;

namespace SmartX.Api.Endpoints;

public static class TelemetryBatchEndpoints
{
    public static void MapTelemetryBatchEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/telemetry").WithTags("Telemetry").RequireAuthorization(); 

        // POST /api/telemetry/batch — accepts raw jagged-array batches
        // (simulating multiple polling cycles), flattens them into an
        // optimised List<float> via TelemetryBatchProcessor, and
        // returns summary statistics.
        group.MapPost("/batch", (TelemetryBatchDto dto) =>
        {
            var processor = new TelemetryBatchProcessor(dto.Batches.Length);

            for (int i = 0; i < dto.Batches.Length; i++)
            {
                processor.SetBatch(i, dto.Batches[i]);
            }

            List<float> flattened = processor.TransferToList();

            return Results.Ok(new
            {
                SensorDeviceId = dto.SensorDeviceId,
                BatchCount = dto.Batches.Length,
                TotalReadings = flattened.Count,
                Average = flattened.Count > 0 ? flattened.Average() : 0,
                Min = flattened.Count > 0 ? flattened.Min() : 0,
                Max = flattened.Count > 0 ? flattened.Max() : 0,
                FlattenedReadings = flattened
            });
        });
    }
}