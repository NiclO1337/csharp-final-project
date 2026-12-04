using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Orbit.Options;

namespace Orbit.Tests.Options;

public class SiteOptionsTests
{
    // The same validator that ValidateDataAnnotations() runs at startup
    private static readonly DataAnnotationValidateOptions<SiteOptions> _validator = new(name: null);

    [Fact]
    public void Validate_AppSettings_Succeeds()
    {
        var options = new SiteOptions();
        new ConfigurationBuilder().AddJsonFile("appsettings.json").Build()
            .GetSection(SiteOptions.SectionName).Bind(options);

        Assert.True(_validator.Validate(name: null, options).Succeeded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a url")]
    public void Validate_MissingOrInvalidUrl_Fails(string url)
    {
        var options = new SiteOptions { SourceCodeUrl = url };

        Assert.True(_validator.Validate(name: null, options).Failed);
    }
}
