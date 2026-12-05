using System.Diagnostics;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.UI.Pages;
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
        var link = RenderAt("/").FindAll("footer a").Single(a => a.TextContent.Trim() == "Resume");

        Assert.Equal("docs/Mark_Hollingsworth_Resume.pdf", link.GetAttribute("href"));
        Assert.Equal("_blank", link.GetAttribute("target"));
    }

    [Theory]
    [InlineData("/", "Home")]
    [InlineData("/about", "About Me")]
    [InlineData("/maps", "Maps")]
    [InlineData("/collectibles", "Collectibles")]
    public void HighlightsOnlyTheCurrentSection(string path, string active)
    {
        var cut = RenderAt(path);

        foreach (var text in new[] { "Home", "About Me", "Maps", "Collectibles" })
        {
            Assert.Equal(text == active, NavLink(cut, text).ClassList.Contains("active"));
        }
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
    public void Index_RendersWelcome()
    {
        Assert.Contains("Welcome!", Render<Portfolio.UI.Pages.Index>().Markup);
    }

    [Fact]
    public void Photography_LoadsCarousel()
    {
        Render<Photography>();

        JSInterop.VerifyInvoke("interop.loadCarousel");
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

public class AddCollectibleTests : UiTestContext
{
    [Fact]
    public void ShowsForm_AndInitializesDatepicker()
    {
        var cut = Render<AddCollectible>();

        Assert.NotNull(cut.Find("form"));
        var call = JSInterop.VerifyInvoke("interop.initDatepicker");
        Assert.Equal("mm-dd-yyyy", call.Arguments[0]);
        Assert.Equal(DateTime.Today.ToShortDateString(), call.Arguments[2]);
    }

    [Fact]
    public void ValidSubmit_SavesCollectible()
    {
        var cut = Render<AddCollectible>();
        cut.Find("#description")
            .Change("1921 Peace Dollar");

        cut.Find("form").Submit();

        Portfolio.Received(1).AddCollectibleAsync(Arg.Is<AddCollectibleRequest>(r => r.Description == "1921 Peace Dollar"));
    }

    [Fact]
    public void InvalidSubmit_DoesNotSave()
    {
        var cut = Render<AddCollectible>();

        cut.Find("form").Submit();

        Portfolio.DidNotReceive().AddCollectibleAsync(Arg.Any<AddCollectibleRequest>());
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

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("abc", true)]
    public void ShowRequestId_OnlyWhenThereIsAnId(string? id, bool expected)
    {
        Assert.Equal(expected, new ErrorModel(NullLogger<ErrorModel>.Instance) { RequestId = id }.ShowRequestId);
    }
}
