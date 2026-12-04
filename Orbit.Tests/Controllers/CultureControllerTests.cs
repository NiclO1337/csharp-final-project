using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Orbit.Controllers;

namespace Orbit.Tests.Controllers;

public class CultureControllerTests
{
    private static (CultureController Controller, HttpContext HttpContext) CreateController()
    {
        var httpContext = new DefaultHttpContext();
        var actionContext = new ActionContext(httpContext, new RouteData(), new ControllerActionDescriptor());
        var controller = new CultureController
        {
            ControllerContext = new ControllerContext(actionContext),
            Url = new UrlHelper(actionContext),
        };
        return (controller, httpContext);
    }

    [Theory]
    [InlineData("sv", "/Cards?page=2", "/Cards?page=2")]
    [InlineData("en", "/", "/")]
    public void Set_SupportedCultureAndLocalUrl_RedirectsBack(string culture, string returnUrl, string expectedUrl)
    {
        var (controller, _) = CreateController();

        var result = Assert.IsType<LocalRedirectResult>(controller.Set(culture, returnUrl));

        Assert.Equal(expectedUrl, result.Url);
    }

    [Theory]
    [InlineData("https://evil.example")]
    [InlineData("//evil.example")]
    [InlineData("/\\evil.example")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    [InlineData(null)]
    public void Set_ForeignOrMissingReturnUrl_RedirectsToStartPage(string? returnUrl)
    {
        var (controller, _) = CreateController();

        var result = Assert.IsType<LocalRedirectResult>(controller.Set("sv", returnUrl));

        Assert.Equal("/", result.Url);
    }

    [Fact]
    public void Set_SupportedCulture_SavesItInASecureCookie()
    {
        var (controller, httpContext) = CreateController();

        controller.Set("sv", "/");

        var cookie = Assert.Single(httpContext.Response.Headers.SetCookie);
        Assert.NotNull(cookie);
        Assert.StartsWith(".AspNetCore.Culture=c%3Dsv%7Cuic%3Dsv;", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("max-age=31536000", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("SV")]
    [InlineData("sv-SE")]
    [InlineData("")]
    [InlineData(null)]
    public void Set_UnsupportedCulture_ReturnsBadRequestWithoutCookie(string? culture)
    {
        var (controller, httpContext) = CreateController();

        Assert.IsType<BadRequestResult>(controller.Set(culture, "/"));
        Assert.Equal(0, httpContext.Response.Headers.SetCookie.Count);
    }
}
