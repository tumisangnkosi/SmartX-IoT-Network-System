using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace SmartX.Shared.Models;
public enum SensorCategory
{
    Environmental,
    PowerConsumption,
    Actuator
}

/// <summary>
/// A registered physical (or simulated) sensor device on the Smart-X mesh.
/// </summary>
public class SensorDevice
{
    public int Id { get; set; }

    [Required]
    [RegularExpression(@"^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$",
        ErrorMessage = "MAC address must be in the format AA:BB:CC:DD:EE:FF")]
    public string MacAddress { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string DeploymentLocation { get; set; } = string.Empty; // e.g. "Sub-Zone B"

    [Required]
    public SensorCategory Category { get; set; }

    public DateTime RegisteredAtUtc { get; set; } = DateTime.UtcNow;

    // Populated later once we build the deployment tree (Step 3)
    public int? DeploymentNodeId { get; set; }

    public List<MediaAttachment> Attachments { get; set; } = new();

}