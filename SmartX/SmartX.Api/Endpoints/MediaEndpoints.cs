using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Api.Services;
using SmartX.Shared.Models;

namespace SmartX.Api.Endpoints;

public static class MediaEndpoints
{
    private static readonly string StorageRoot = Path.Combine(
    Directory.GetParent(AppContext.BaseDirectory)!.Parent!.Parent!.Parent!.FullName, "Storage");

    public static void MapMediaEndpoints(this WebApplication app)
    {
        Directory.CreateDirectory(StorageRoot); // ensure the folder exists on startup

        var group = app.MapGroup("/api/media").WithTags("Media").RequireAuthorization(); 

        // POST /api/media/upload — multipart file upload, encrypted at rest
        group.MapPost("/upload", async (
            HttpRequest request,
            SmartXDbContext db,
            FileEncryptionService encryption) =>
        {
            if (!request.HasFormContentType)
                return Results.BadRequest("Request must be multipart/form-data.");

            var form = await request.ReadFormAsync();
            var file = form.Files.GetFile("file");
            var sensorIdRaw = form["sensorDeviceId"].ToString();

            if (file is null || file.Length == 0)
                return Results.BadRequest("No file was uploaded.");

            if (!int.TryParse(sensorIdRaw, out int sensorDeviceId))
                return Results.BadRequest("A valid sensorDeviceId is required.");

            bool sensorExists = await db.SensorDevices.AnyAsync(s => s.Id == sensorDeviceId);
            if (!sensorExists)
                return Results.NotFound($"Sensor {sensorDeviceId} does not exist.");

            // Unique stored filename — never trust the original filename for storage paths.
            var storedFileName = $"{Guid.NewGuid()}.enc";
            var storedPath = Path.Combine(StorageRoot, storedFileName);

            await using (var uploadStream = file.OpenReadStream())
            {
                await encryption.EncryptToFileAsync(uploadStream, storedPath);
            }

            var attachment = new MediaAttachment
            {
                SensorDeviceId = sensorDeviceId,
                OriginalFileName = file.FileName,
                StoredFilePath = storedFileName, // store relative name, not full path
                ContentType = file.ContentType,
                FileSizeBytes = file.Length,
                UploadedAtUtc = DateTime.UtcNow
            };

            db.MediaAttachments.Add(attachment);
            await db.SaveChangesAsync();

            return Results.Created($"/api/media/{attachment.Id}", attachment);
        });

        // GET /api/media/sensor/{sensorDeviceId} — list attachments for a sensor
        group.MapGet("/sensor/{sensorDeviceId:int}", async (int sensorDeviceId, SmartXDbContext db) =>
        {
            var attachments = await db.MediaAttachments
                .Where(a => a.SensorDeviceId == sensorDeviceId)
                .OrderByDescending(a => a.UploadedAtUtc)
                .ToListAsync();

            return Results.Ok(attachments);
        });

        // GET /api/media/{id}/download — decrypts and streams the file back
        group.MapGet("/{id:int}/download", async (int id, SmartXDbContext db, FileEncryptionService encryption) =>
        {
            var attachment = await db.MediaAttachments.FindAsync(id);
            if (attachment is null)
                return Results.NotFound();

            var storedPath = Path.Combine(StorageRoot, attachment.StoredFilePath);
            if (!File.Exists(storedPath))
                return Results.NotFound("Stored file is missing on disk.");

            var decryptedBytes = await encryption.DecryptFromFileAsync(storedPath);

            return Results.File(decryptedBytes, attachment.ContentType, attachment.OriginalFileName);
        });
    }
}