using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Shared.Models;

/// <summary>
/// Metadata for a file (config, photo, log) attached to a sensor profile.
/// The actual file bytes are stored encrypted on disk; this record
/// tracks where and how to retrieve/decrypt it.
/// </summary>
public class MediaAttachment
{
    public int Id { get; set; }

    public int SensorDeviceId { get; set; }
    public SensorDevice? SensorDevice { get; set; }

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFilePath { get; set; } = string.Empty; // encrypted file on disk
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}