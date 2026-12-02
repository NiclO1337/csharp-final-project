using System.ComponentModel.DataAnnotations;

namespace Orbit.Options;

/// <summary>Settings for the app day, bound from the "Time" section of appsettings.json.</summary>
public sealed class TimeOptions
{
    public const string SectionName = "Time";

    /// <summary>IANA time zone id, for example "Europe/Stockholm".</summary>
    [Required]
    public string TimeZoneId { get; set; } = string.Empty;

    /// <summary>The local hour (0–23) when a new app day starts.</summary>
    [Range(0, 23)]
    [Required]
    public int? DayStartHour { get; set; }
}
