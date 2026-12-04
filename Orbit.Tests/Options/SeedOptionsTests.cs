using Microsoft.Extensions.Options;
using Orbit.Options;

namespace Orbit.Tests.Options;

public class SeedOptionsTests
{
    // The same validator that ValidateDataAnnotations() runs at startup
    private static readonly DataAnnotationValidateOptions<SeedOptions> _validator = new(name: null);

    [Theory]
    [InlineData(null, null, false)]
    [InlineData("", " ", false)]   // an App Service setting left empty means "not set"
    [InlineData("admin@example.com", "a-placeholder-Password1", true)]
    public void Validate_BothOrNeither_SucceedsAndTellsIfConfigured(string? email, string? password, bool expectedConfigured)
    {
        var options = new SeedOptions { AdminEmail = email, AdminPassword = password };

        Assert.True(_validator.Validate(name: null, options).Succeeded);
        Assert.Equal(expectedConfigured, options.IsAdminConfigured);
    }

    [Theory]
    [InlineData("admin@example.com", null)]   // password setting missing or misspelled
    [InlineData(null, "a-placeholder-Password1")]
    [InlineData(" ", "a-placeholder-Password1")]
    public void Validate_OnlyOneSet_Fails(string? email, string? password)
    {
        var options = new SeedOptions { AdminEmail = email, AdminPassword = password };

        Assert.True(_validator.Validate(name: null, options).Failed);
    }
}
