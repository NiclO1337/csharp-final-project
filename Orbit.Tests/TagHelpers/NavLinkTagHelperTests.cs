using Orbit.TagHelpers;

namespace Orbit.Tests.TagHelpers;

public class NavLinkTagHelperTests
{
    [Theory]
    // MVC links match on the controller, whatever the action
    [InlineData("", "Cards", null, null, "Cards", null, true)]
    [InlineData(null, "Cards", null, null, "Cards", null, true)]          // no asp-area = empty area
    [InlineData("", "cards", null, null, "Cards", null, true)]            // route values ignore case
    [InlineData("", "Cards", null, null, "Home", null, false)]
    // Razor Page links (Identity) match on the exact page
    [InlineData("Identity", null, "/Account/Login", "Identity", null, "/Account/Login", true)]
    [InlineData("Identity", null, "/Account/Login", "Identity", null, "/Account/Register", false)]
    // A controller link is never current on a Razor Page, and areas must match
    [InlineData("", "Home", null, "Identity", null, "/Account/Login", false)]
    [InlineData("", "Home", null, null, null, "/Error", false)]
    [InlineData("Identity", null, "/Account/Login", null, null, "/Account/Login", false)]
    public void IsCurrent_LinkAndCurrentRoute_ReturnsWhetherLinkIsCurrentPage(
        string? linkArea, string? linkController, string? linkPage,
        string? currentArea, string? currentController, string? currentPage,
        bool expected)
    {
        Assert.Equal(expected, NavLinkTagHelper.IsCurrent(
            linkArea, linkController, linkPage, currentArea, currentController, currentPage));
    }
}
