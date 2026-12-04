using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

namespace Orbit.Options;

/// <summary>
/// The first admin account, bound from the "Seed" section. Secret: only in user secrets (development)
/// or App Service settings (production), never in appsettings.json. Both empty = no seeding.
/// </summary>
public sealed class SeedOptions : IValidatableObject
{
    public const string SectionName = "Seed";

    /// <summary>Its format is checked by Identity when the account is created (error InvalidEmail).</summary>
    public string? AdminEmail { get; set; }

    public string? AdminPassword { get; set; }

    /// <summary>True when both settings are set. Then the compiler also knows that neither is null.</summary>
    [MemberNotNullWhen(true, nameof(AdminEmail), nameof(AdminPassword))]
    public bool IsAdminConfigured => !string.IsNullOrWhiteSpace(AdminEmail) && !string.IsNullOrWhiteSpace(AdminPassword);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Half a configuration is almost always a typo in a setting name: stop instead of silently skipping
        if (string.IsNullOrWhiteSpace(AdminEmail) != string.IsNullOrWhiteSpace(AdminPassword))
        {
            yield return new ValidationResult(
                $"Set both {SectionName}:{nameof(AdminEmail)} and {SectionName}:{nameof(AdminPassword)}, or neither.",
                [nameof(AdminEmail), nameof(AdminPassword)]);
        }
    }
}
