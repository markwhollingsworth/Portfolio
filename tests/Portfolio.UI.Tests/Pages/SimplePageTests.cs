using Bunit.TestDoubles;
using System.Diagnostics;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.UI.Pages;
using Portfolio.UI.Security;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class LoadingIndicatorTests : BunitContext
{
    [Fact]
    public void DefaultsToGenericText_ForScreenReaders()
    {
        var cut = Render<LoadingIndicator>();

        Assert.Equal("status", cut.Find(".loading-indicator").GetAttribute("role"));
        Assert.Equal("Loading…", cut.Find(".visually-hidden").TextContent);
        Assert.Equal(3, cut.FindAll(".bounce-loader > div").Count);
    }

    [Fact]
    public void UsesCustomText()
    {
        var cut = Render<LoadingIndicator>(p => p.Add(x => x.Text, "Loading maps…"));

        Assert.Equal("Loading maps…", cut.Find(".visually-hidden").TextContent);
    }
}

public class MainLayoutTests : BunitContext
{
    private readonly BunitAuthorizationContext _auth;

    public MainLayoutTests() => _auth = AddAuthorization();

    private IRenderedComponent<MainLayout> RenderAt(string path)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(path);
        return Render<MainLayout>(p => p.Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p id='body'>page</p>"))));
    }

    private static AngleSharp.Dom.IElement NavLink(IRenderedComponent<MainLayout> cut, string text) =>
        cut.FindAll("#mainNav a").Single(a => a.TextContent.Trim() == text);

    [Fact]
    public void RendersBody()
    {
        Assert.Equal("page", RenderAt("/").Find("#body").TextContent);
    }

    [Fact]
    public void FooterResumeLink_OpensThePdfInANewTab()
    {
        var link = RenderAt("/").FindAll("#footerUseful a").Single(a => a.TextContent.Trim() == "Resume (PDF)");

        Assert.Equal(SiteLinks.ResumePdf, link.GetAttribute("href"));
        Assert.Equal("docs/Mark_Hollingsworth_Resume.pdf", SiteLinks.ResumePdf);
        Assert.Equal("_blank", link.GetAttribute("target"));
    }

    [Fact]
    public void FooterSitemapLink_OpensTheXmlSitemap_InANewTab()
    {
        var link = RenderAt("/").Find("#footerUseful #footerSitemapLink");

        Assert.Equal("Sitemap", link.TextContent.Trim());
        Assert.Equal("/sitemap.xml", link.GetAttribute("href"));
        // A same-tab link would be caught by the Blazor router, which has no /sitemap.xml page.
        Assert.Equal("_blank", link.GetAttribute("target"));
    }

    [Fact]
    public void FooterExplore_ListsEverySection_ForPhonesWhereTheNavIsCollapsed()
    {
        var links = RenderAt("/").FindAll("#footerExplore a")
            .Select(a => (a.TextContent.Trim(), a.GetAttribute("href"))).ToArray();

        Assert.Equal(
            [("Home", "/"), ("Maps", "/maps"), ("Collectibles", "/collectibles"), ("Photography", "/photography"), ("Resume", "/resume")],
            links);
    }

    [Fact]
    public void FooterExternalLinks_OpenSafelyInANewTab()
    {
        var external = RenderAt("/").FindAll("footer a").Where(a => a.GetAttribute("target") == "_blank").ToList();

        Assert.NotEmpty(external);
        Assert.All(external, a => Assert.Contains("noopener", a.GetAttribute("rel") ?? ""));
    }

    private static readonly string[] NavOrder = ["Home", "Maps", "Collectibles", "Photography", "Resume"];

    [Fact]
    public void HeaderNav_EndsWithResume_RightAfterPhotography()
    {
        var links = RenderAt("/").FindAll("#mainNav a").Select(a => a.TextContent.Trim()).ToArray();

        Assert.Equal(NavOrder, links);
        Assert.Equal("/resume", NavLink(RenderAt("/"), "Resume").GetAttribute("href"));
        Assert.DoesNotContain("About Me", links);
    }

    [Theory]
    [InlineData("/", "Home")]
    [InlineData("/maps", "Maps")]
    [InlineData("/collectibles", "Collectibles")]
    [InlineData("/photography", "Photography")]
    [InlineData("/resume", "Resume")]
    public void HighlightsOnlyTheCurrentSection(string path, string active)
    {
        var cut = RenderAt(path);

        foreach (var text in NavOrder)
        {
            Assert.Equal(text == active, NavLink(cut, text).ClassList.Contains("active"));
        }
    }

    [Fact]
    public void FooterLocation_LinksToGoogleMapsInANewTab()
    {
        var link = RenderAt("/").FindAll("footer a").Single(a => a.TextContent.Trim() == "West Hartford, CT");

        Assert.Equal(MainLayout.LocationMapUrl, link.GetAttribute("href"));
        Assert.StartsWith("https://www.google.com/maps/", MainLayout.LocationMapUrl);
        Assert.Contains("West+Hartford", MainLayout.LocationMapUrl);
        Assert.Equal("_blank", link.GetAttribute("target"));
        Assert.Equal("noopener", link.GetAttribute("rel"));
    }

    [Fact]
    public void FooterColumns_PutContactInfoRightAfterTheIntro()
    {
        var columns = RenderAt("/").FindAll(".footer-columns > div").Select(c => c.QuerySelector("h5")!.TextContent.Trim()).ToArray();

        Assert.Equal(["MARK HOLLINGSWORTH", "CONTACT INFO", "EXPLORE", "USEFUL LINKS"], columns);
    }

    [Fact]
    public void FooterIntro_SaysSeniorSoftwareDeveloper()
    {
        var intro = RenderAt("/").Find(".footer-about").TextContent;

        Assert.Contains("Senior Software Developer", intro);
        Assert.DoesNotContain("C#/.NET", intro);
    }

    [Fact]
    public void FooterCopyright_EndsWithAPeriod()
    {
        var copyright = RenderAt("/").FindAll(".footer-copyright p").Single(p => p.TextContent.Contains("All Rights")).TextContent.Trim();

        Assert.EndsWith("All Rights Reserved.", copyright);
    }

    [Fact]
    public void FooterAdmin_IsHidden_WhenSignedOut()
    {
        var cut = RenderAt("/");

        Assert.Empty(cut.FindAll("#footerAdmin"));
        Assert.DoesNotContain("ADMIN", cut.Find("footer").TextContent);
        Assert.Contains("Sign in", cut.Find("#footerAccount").TextContent);
    }

    [Fact]
    public void FooterAdmin_ListsAdminLinks_ForTheOwner()
    {
        _auth.SetAuthorized("Owner");
        _auth.SetPolicies(CollectibleAdmin.PolicyName);

        var admin = RenderAt("/").Find("#footerAdmin");

        Assert.Equal("ADMIN", admin.QuerySelector("h5")!.TextContent);
        var links = admin.QuerySelectorAll("a").ToDictionary(a => a.TextContent.Trim(), a => a.GetAttribute("href"));
        Assert.Equal("/collectible/add", links["Add collectible"]);
        Assert.Equal("/photography/manage", links["Manage photos"]);
        Assert.Equal(2, links.Count);
    }

    [Fact]
    public void FooterAdmin_ShowsForAnySignedInUser_ButOnlyOwnerGetsLinks()
    {
        _auth.SetAuthorized("Someone");

        var admin = RenderAt("/").Find("#footerAdmin");

        Assert.Empty(admin.QuerySelectorAll("a"));
        Assert.Contains("doesn't have admin access", admin.TextContent);
    }

    [Fact]
    public void SignOut_StaysInTheCopyrightLine_WithoutAdminLinks()
    {
        _auth.SetAuthorized("Owner");
        _auth.SetPolicies(CollectibleAdmin.PolicyName);

        var account = RenderAt("/").Find("#footerAccount");

        Assert.Equal("Sign out", account.TextContent.Trim());
        Assert.Single(account.QuerySelectorAll("a"));
    }

    [Fact]
    public void HomeIsNotHighlighted_OnNestedPages()
    {
        Assert.False(NavLink(RenderAt("/collectible/1/5"), "Home").ClassList.Contains("active"));
    }
}

public class StaticPageTests : UiTestContext
{
    [Fact]
    public void Index_GreetsVisitors_WithoutTheOldWelcome()
    {
        var cut = Render<Portfolio.UI.Pages.Index>();

        Assert.Contains("Hi, I'm Mark. I write code by day", cut.Find("#homeGreeting").TextContent);
        Assert.Contains("took the long way", cut.Find("#homeTagline").TextContent);
        Assert.DoesNotContain("Welcome!", cut.Markup);
        Assert.DoesNotContain("Thank you for dropping by!", cut.Markup);
    }

    [Fact]
    public void AddCurrency_ShowsLoadingIndicator()
    {
        Assert.NotNull(Render<AddCurrency>().FindComponent<LoadingIndicator>());
    }

    [Fact]
    public void AddStamp_Renders()
    {
        Assert.False(string.IsNullOrWhiteSpace(Render<AddStamp>().Markup));
    }
}

public class ErrorModelTests
{
    [Fact]
    public void OnGet_UsesTraceIdentifier_WhenThereIsNoActivity()
    {
        var previous = Activity.Current;
        Activity.Current = null;
        try
        {
            var model = new ErrorModel(NullLogger<ErrorModel>.Instance)
            {
                PageContext = new PageContext { HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-123" } },
            };

            model.OnGet();

            Assert.Equal("trace-123", model.RequestId);
            Assert.True(model.ShowRequestId);
        }
        finally
        {
            Activity.Current = previous;
        }
    }

    [Fact]
    public void OnGet_PrefersCurrentActivityId()
    {
        using var activity = new Activity("request").Start();
        var model = new ErrorModel(NullLogger<ErrorModel>.Instance)
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-123" } },
        };

        model.OnGet();

        Assert.Equal(activity.Id, model.RequestId);
    }

    [Fact]
    public void OnPost_AlsoRecordsTheRequestId_ForFailedFormPosts()
    {
        var previous = Activity.Current;
        Activity.Current = null;
        try
        {
            var model = new ErrorModel(NullLogger<ErrorModel>.Instance)
            {
                PageContext = new PageContext { HttpContext = new DefaultHttpContext { TraceIdentifier = "post-456" } },
            };

            model.OnPost();

            Assert.Equal("post-456", model.RequestId);
        }
        finally
        {
            Activity.Current = previous;
        }
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("abc", true)]
    public void ShowRequestId_OnlyWhenThereIsAnId(string? id, bool expected)
    {
        Assert.Equal(expected, new ErrorModel(NullLogger<ErrorModel>.Instance) { RequestId = id }.ShowRequestId);
    }
}
