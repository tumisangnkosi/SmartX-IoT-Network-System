using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Shared.Models;

/// <summary>
/// Identifies the underlying data type of a telemetry reading.
/// Used because generic type parameters (T) do not survive JSON
/// serialisation across the HTTP boundary — the API needs this
/// tag to know which concrete TelemetryPacket&lt;T&gt; to reconstruct.
/// </summary>
public enum TelemetryKind
{
    FloatReading,   // e.g. soil moisture, temperature
    IntReading,     // e.g. power wattage
    BoolReading     // e.g. valve open/closed state
}
