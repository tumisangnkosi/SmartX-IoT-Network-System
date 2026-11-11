using System;
using System.ComponentModel.DataAnnotations;

namespace SmartX.Shared.Dto;

/// <summary>
/// The shape sent from client to API when registering a new sensor.
/// Deliberately excludes server-generated fields (Id, RegisteredAtUtc).
/// </summary>
public class SensorRegistrationDto
{
    [Required]
    [RegularExpression(@"^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$",
        ErrorMessage = "MAC address must be in the format AA:BB:CC:DD:EE:FF")]
    public string MacAddress { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string DeploymentLocation { get; set; } = string.Empty;

    [Required]
    public int Category { get; set; } // maps to SensorCategory enum (0/1/2)
}
