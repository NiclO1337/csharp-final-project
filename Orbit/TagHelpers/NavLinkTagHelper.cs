using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Orbit.TagHelpers;

/// <summary>
/// Marks a navbar link as the current page: <c>&lt;a orbit-nav-link asp-controller="Cards" ...&gt;</c> gets
/// <c>aria-current="page"</c> (for screen readers) and the <c>active</c> class (the dark pill) when it points
/// at the page being shown. MVC links match on the controller, so every Cards page marks "Your cards";
/// Razor Page links (Identity) match on the exact page.
/// </summary>
[HtmlTargetElement("a", Attributes = MarkerAttribute)]
public class NavLinkTagHelper : TagHelper
{
    private const string MarkerAttribute = "orbit-nav-link";

    /// <summary>Set by the framework for every view.</summary>
    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext? ViewContext { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var current = ViewContext?.RouteData.Values
            ?? throw new InvalidOperationException($"{nameof(NavLinkTagHelper)} can only be used in a view.");

        output.Attributes.RemoveAll(MarkerAttribute);

        var isCurrent = IsCurrent(
            linkArea: AttributeValue(context, "asp-area"),
            linkController: AttributeValue(context, "asp-controller"),
            linkPage: AttributeValue(context, "asp-page"),
            currentArea: current["area"] as string,
            currentController: current["controller"] as string,
            currentPage: current["page"] as string);

        if (isCurrent)
        {
            output.Attributes.SetAttribute("aria-current", "page");
            output.AddClass("active", HtmlEncoder.Default);
        }
    }

    /// <summary>True when a link with these route values points at the current page.</summary>
    public static bool IsCurrent(
        string? linkArea, string? linkController, string? linkPage,
        string? currentArea, string? currentController, string? currentPage)
    {
        // A missing area and an empty area both mean "no area"
        if (!string.Equals(linkArea ?? string.Empty, currentArea ?? string.Empty, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (linkPage is not null)
        {
            return string.Equals(linkPage, currentPage, StringComparison.OrdinalIgnoreCase);
        }

        return linkController is not null
            && currentPage is null
            && string.Equals(linkController, currentController, StringComparison.OrdinalIgnoreCase);
    }

    private static string? AttributeValue(TagHelperContext context, string name) =>
        context.AllAttributes.TryGetAttribute(name, out var attribute) ? attribute.Value?.ToString() : null;
}
