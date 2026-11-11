namespace SmartX.Shared.Models;

public class AutomatedInsight
{
    public int SensorDeviceId { get; set; }

    public string Title { get; set; } = "";

    public string Description { get; set; } = "";

    public string SuggestedAction { get; set; } = "";

    public string Severity { get; set; } = "Info";

    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
}
