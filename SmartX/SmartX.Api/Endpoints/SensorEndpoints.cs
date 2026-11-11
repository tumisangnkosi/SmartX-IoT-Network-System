using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Api.Services;
using SmartX.Shared.Dto;
using SmartX.Shared.Models;

namespace SmartX.Api.Endpoints;

public static class SensorEndpoints
{
    public static void MapSensorEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/sensors")
            .WithTags("Sensors")
            .RequireAuthorization();

        // POST /api/sensors — register a new sensor device
        group.MapPost("/", async (SensorRegistrationDto dto, SmartXDbContext db, RealTimeDataStore dataStore) =>
        {
            // Server-side validation backstop — never trust the client alone.
            var validationContext = new System.ComponentModel.DataAnnotations.ValidationContext(dto);
            var validationResults = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
            bool isValid = System.ComponentModel.DataAnnotations.Validator.TryValidateObject(
                dto, validationContext, validationResults, validateAllProperties: true);

            if (!isValid)
            {
                return Results.ValidationProblem(
                    validationResults.ToDictionary(
                        r => r.MemberNames.FirstOrDefault() ?? "Error",
                        r => new[] { r.ErrorMessage ?? "Invalid value." }));
            }

            bool macExists = await db.SensorDevices.AnyAsync(s => s.MacAddress == dto.MacAddress);
            if (macExists)
            {
                return Results.Conflict($"A sensor with MAC address {dto.MacAddress} is already registered.");
            }

            var sensor = new SensorDevice
            {
                MacAddress = dto.MacAddress,
                DeploymentLocation = dto.DeploymentLocation,
                Category = (SensorCategory)dto.Category,
                RegisteredAtUtc = DateTime.UtcNow
            };

            db.SensorDevices.Add(sensor);
            await db.SaveChangesAsync();

            // Add the saved device to our fast lookup dictionary.
            dataStore.RegisterDevice(sensor);

            return Results.Created($"/api/sensors/{sensor.Id}", sensor);
        });

        // GET /api/sensors — list all registered sensors
        group.MapGet("/", async (SmartXDbContext db) =>
        {
            var sensors = await db.SensorDevices
                .OrderByDescending(s => s.RegisteredAtUtc)
                .ToListAsync();

            return Results.Ok(sensors);
        });

        // GET /api/sensors/{id} — fetch a single sensor with its attachments
        group.MapGet("/{id:int}", async (int id, SmartXDbContext db) =>
        {
            var sensor = await db.SensorDevices
                .Include(s => s.Attachments)
                .FirstOrDefaultAsync(s => s.Id == id);

            return sensor is not null ? Results.Ok(sensor) : Results.NotFound();
        });


        // GET /api/sensors/lookup/{macAddress}
        group.MapGet("/lookup/{macAddress}", (
            string macAddress,
            RealTimeDataStore dataStore) =>
        {
            var device = dataStore.FindDevice(macAddress);

            if (device is null)
            {
                return Results.NotFound(
                    "No registered device was found with that MAC address.");
            }

            return Results.Ok(device);
        });

    }
}