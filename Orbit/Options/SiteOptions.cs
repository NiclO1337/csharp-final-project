using System.ComponentModel.DataAnnotations;

namespace Orbit.Options;

/// <summary>Links and other content settings for the site, bound from the "Site" section of appsettings.json.</summary>
public sealed class SiteOptions
{
    public const string SectionName = "Site";

    /// <summary>The public repository, linked in the footer.</summary>
    [Required]
    [Url]
    public string SourceCodeUrl { get; set; } = string.Empty;
}
