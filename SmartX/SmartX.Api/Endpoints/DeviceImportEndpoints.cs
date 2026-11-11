using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Api.Services;
using SmartX.Shared.Dto;
using SmartX.Shared.Models;
using System.ComponentModel.DataAnnotations;

namespace SmartX.Api.Endpoints;

public static class DeviceImportEndpoints
{
    public static void MapDeviceImportEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/device-import")
            .WithTags("Device Import")
            .RequireAuthorization();

        group.MapPost("/", async (
            HttpRequest request,
            SmartXDbContext db,
            RealTimeDataStore dataStore) =>
        {
            if (!request.HasFormContentType)
                return Results.BadRequest(
                    "A multipart file upload is required.");

            var form = await request.ReadFormAsync();
            var file = form.Files.GetFile("file");

            if (file is null || file.Length == 0)
                return Results.BadRequest("Select a TXT file.");

            if (!Path.GetExtension(file.FileName)
                .Equals(".txt", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest("Only TXT files are allowed.");

            if (file.Length > 1024 * 1024)
                return Results.BadRequest(
                    "Maximum file size is 1 MB.");

            var existingDevices = await db.SensorDevices
                .AsNoTracking()
                .ToListAsync();

            var knownMacs = new HashSet<string>(
                existingDevices.Select(d => d.MacAddress.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var newDevices = new List<SensorDevice>();
            var errors = new List<string>();
            int skipped = 0;
            int lineNumber = 0;

            await using var stream = file.OpenReadStream();

            using var reader = new StreamReader(stream);

            while (await reader.ReadLineAsync() is { } line)
            {
                lineNumber++;

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var parts = line.Split(',');

                if (parts.Length != 3 ||
                    !int.TryParse(parts[2].Trim(), out int category))
                {
                    errors.Add($"Line {lineNumber}: Invalid format.");
                    continue;
                }

                var dto = new SensorRegistrationDto
                {
                    MacAddress = parts[0].Trim(),
                    DeploymentLocation = parts[1].Trim(),
                    Category = category
                };

                var validationResults = new List<ValidationResult>();

                bool valid = Validator.TryValidateObject(
                    dto,
                    new ValidationContext(dto),
                    validationResults,
                    validateAllProperties: true);

                if (!valid ||
                    !Enum.IsDefined(typeof(SensorCategory), category))
                {
                    errors.Add($"Line {lineNumber}: Invalid device data.");
                    continue;
                }

                if (!knownMacs.Add(dto.MacAddress))
                {
                    skipped++;
                    continue;
                }

                newDevices.Add(new SensorDevice
                {
                    MacAddress = dto.MacAddress,
                    DeploymentLocation = dto.DeploymentLocation,
                    Category = (SensorCategory)dto.Category,
                    RegisteredAtUtc = DateTime.UtcNow
                });
            }

            if (newDevices.Count > 0)
            {
                db.SensorDevices.AddRange(newDevices);
                await db.SaveChangesAsync();

                foreach (var device in newDevices)
                    dataStore.RegisterDevice(device);
            }

            return Results.Ok(new
            {
                Imported = newDevices.Count,
                Skipped = skipped,
                Rejected = errors.Count,
                Errors = errors
            });
        });
    }
}
