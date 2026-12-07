using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.UI.Pages;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class PageNotFoundTests : BunitContext
{
    [Fact]
    public void Defaults_FollowTheTemplate_WithTheSitesOwnLinks()
    {
        var cut = Render<PageNotFound>();

        Assert.Equal("404 - Page Not Found", cut.Find("h1").TextContent);
        Assert.Equal("404!", cut.Find(".http-error-main h2").TextContent);
        Assert.Equal(PageNotFound.DefaultMessage, cut.Find("#notFoundMessage").TextContent);
        Assert.Equal(
            ["/", "/maps", "/collectibles", "/photography", "/resume"],
            cut.FindAll("#notFoundLinks a").Select(a => a.GetAttribute("href")).ToArray());
        Assert.Equal("Page Not Found", cut.Find(".breadcrumb li.active").TextContent);
    }

    [Fact]
    public void TitleAndMessage_CanBeSpecific()
    {
        var cut = Render<PageNotFound>(p => p.Add(x => x.Title, "Map Not Found").Add(x => x.Message, "No such map."));

        Assert.Equal("404 - Map Not Found", cut.Find("h1").TextContent);
        Assert.Equal("No such map.", cut.Find("#notFoundMessage").TextContent);
    }
}

public class RouterNotFoundTests : UiTestContext
{
    [Fact]
    public void UnknownAddress_ShowsThe404Page_InsideTheSiteLayout()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/no-such-page");

        var cut = Render<App>();

        cut.WaitForAssertion(() => Assert.Equal("404 - Page Not Found", cut.Find("h1").TextContent));
        Assert.NotNull(cut.Find("#mainNav"));
        Assert.NotNull(cut.Find("footer"));
    }
}

public class ServerErrorTests : BunitContext
{
    [Fact]
    public void FollowsTheTemplate_WithAWayHome()
    {
        var cut = Render<ServerError>();

        Assert.Equal("500!", cut.Find(".http-error-main h2").TextContent);
        Assert.Contains("UNEXPECTED ERROR", cut.Markup);
        Assert.Equal("/", cut.Find("#serverErrorHome").GetAttribute("href"));
        Assert.Equal("alert", cut.Find(".server-error").GetAttribute("role"));
    }

    [Fact]
    public void RequestId_IsShownOnlyWhenKnown()
    {
        Assert.Empty(Render<ServerError>().FindAll("#serverErrorRequestId"));

        var cut = Render<ServerError>(p => p.Add(x => x.RequestId, "00-abc-01"));

        Assert.Equal("00-abc-01", cut.Find("#serverErrorRequestId code").TextContent);
    }

    [Fact]
    public void TryAgain_IsOffered_OnlyWhenThereIsSomethingToRetry()
    {
        Assert.Empty(Render<ServerError>().FindAll("#serverErrorRetry"));

        var retried = 0;
        var cut = Render<ServerError>(p => p.Add(x => x.OnRetry, () => retried++));
        cut.Find("#serverErrorRetry").Click();

        Assert.Equal(1, retried);
    }
}

public class LayoutErrorBoundaryTests : BunitContext
{
    public LayoutErrorBoundaryTests() => AddAuthorization();

    /// <summary>A page that throws while rendering until it is told not to.</summary>
    private sealed class FlakyPage : ComponentBase
    {
        public static bool Fail { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            if (Fail) throw new InvalidOperationException("page failed");
            builder.AddMarkupContent(0, "<p id='flaky'>working</p>");
        }
    }

    private static RenderFragment Page<T>() where T : IComponent => b =>
    {
        b.OpenComponent<T>(0);
        b.CloseComponent();
    };

    private IRenderedComponent<MainLayout> RenderLayout(RenderFragment body) =>
        Render<MainLayout>(p => p.Add(x => x.Body, body));

    [Fact]
    public void FailingPage_ShowsTheErrorMessage_AndKeepsHeaderAndFooter()
    {
        FlakyPage.Fail = true;

        var cut = RenderLayout(Page<FlakyPage>());

        Assert.NotNull(cut.Find("#pageError .server-error"));
        Assert.NotNull(cut.Find("#mainNav"));
        Assert.NotNull(cut.Find("footer"));
        Assert.DoesNotContain("page failed", cut.Markup);
    }

    [Fact]
    public void TryAgain_RendersThePageAgain()
    {
        FlakyPage.Fail = true;
        var cut = RenderLayout(Page<FlakyPage>());

        FlakyPage.Fail = false;
        cut.Find("#serverErrorRetry").Click();

        Assert.Equal("working", cut.Find("#flaky").TextContent);
        Assert.Empty(cut.FindAll("#pageError"));
    }

    [Fact]
    public void NavigatingToAnotherPage_ClearsTheError()
    {
        FlakyPage.Fail = true;
        var cut = RenderLayout(Page<FlakyPage>());
        Assert.NotNull(cut.Find("#pageError"));

        cut.Render(p => p.Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p id='next'>next page</p>"))));

        Assert.Equal("next page", cut.Find("#next").TextContent);
        Assert.Empty(cut.FindAll("#pageError"));
    }

    [Fact]
    public void ErrorBar_HasAReloadLink_ForWhenTheConnectionDies()
    {
        var host = File.ReadAllText(Path.Combine(SolutionRoot(), "Portfolio.UI", "Pages", "_Host.cshtml"));
        var bar = host[host.IndexOf("<div id=\"blazor-error-ui\"", StringComparison.Ordinal)..];
        bar = bar[..(bar.IndexOf("</div>", StringComparison.Ordinal) + 6)];

        Assert.Contains("class=\"reload\"", bar);
        Assert.Contains("class=\"dismiss\"", bar);
        Assert.Contains("Something went wrong", bar);
    }

    [Fact]
    public void ReconnectBar_ReplacesBlazorsDefault_WithOurOwnWording()
    {
        var host = File.ReadAllText(Path.Combine(SolutionRoot(), "Portfolio.UI", "Pages", "_Host.cshtml"));
        var start = host.IndexOf("<div id=\"components-reconnect-modal\"", StringComparison.Ordinal);
        Assert.True(start >= 0, "Without this element Blazor shows its own \"Rejoining the server\" box.");
        Assert.True(start < host.IndexOf("_framework/blazor.server.js", StringComparison.Ordinal));

        var bar = host[start..];
        Assert.Contains("Reconnecting", bar);
        Assert.Contains("location.reload()", bar);

        var css = File.ReadAllText(Path.Combine(SolutionRoot(), "Portfolio.UI", "wwwroot", "css", "custom.css"));
        foreach (var state in new[] { "show", "failed", "rejected" })
            Assert.Contains($"#components-reconnect-modal.components-reconnect-{state}", css);
    }

    private static string SolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Portfolio.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Portfolio.sln not found above the test output.");
    }
}

public class MissingRecordTests : UiTestContext
{
    [Fact]
    public void MissingMap_ShowsMapNotFound_InsteadOfSpinningForever()
    {
        Portfolio.GetMapByIdAsync(404).Returns((MapModel?)null);

        var cut = Render<Map>(p => p.Add(x => x.Id, 404));

        cut.WaitForAssertion(() => Assert.Equal("404 - Map Not Found", cut.Find("h1").TextContent));
        Assert.Empty(cut.FindComponents<LoadingIndicator>());
    }

    [Fact]
    public void MissingCollectible_ShowsCollectibleNotFound()
    {
        Portfolio.GetCollectibleByIdAsync(404, CollectibleType.Coin).Returns((CollectibleModel?)null);

        var cut = Render<Item>(p => p.Add(x => x.Id, 404).Add(x => x.CollectibleType, 1));

        cut.WaitForAssertion(() => Assert.Equal("404 - Collectible Not Found", cut.Find("h1").TextContent));
        Assert.Empty(cut.FindAll("#deleteCollectible"));
    }

    [Fact]
    public void LoadingCollectible_ShowsALoadingIndicator_NotNotFound()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(new TaskCompletionSource<CollectibleModel?>().Task);

        var cut = Render<Item>(p => p.Add(x => x.Id, 5).Add(x => x.CollectibleType, 1));

        Assert.Equal("Loading collectible…", cut.FindComponent<LoadingIndicator>().Instance.Text);
        Assert.DoesNotContain("Not Found", cut.Markup);
    }

    [Fact]
    public void CollectibleLookupFailure_ReachesTheErrorBoundary_InsteadOfLookingLikeAnEmptyItem()
    {
        Portfolio.GetCollectibleByIdAsync(Arg.Any<int>(), Arg.Any<CollectibleType>())
            .Returns<CollectibleModel?>(_ => throw new InvalidOperationException("db down"));

        var cut = Render<ErrorBoundary>(p => p.AddChildContent<Item>(item => item.Add(x => x.Id, 5).Add(x => x.CollectibleType, 1)));

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find(".blazor-error-boundary")));
        Assert.Empty(cut.FindAll("h1"));
    }
}

public class PageHeaderTests : BunitContext
{
    [Fact]
    public void ShowsTitleSubtitleAndBreadcrumb()
    {
        var cut = Render<PageHeader>(p => p
            .Add(x => x.Title, "Arizona Highway Maps")
            .Add(x => x.Subtitle, "1930-1993")
            .Add(x => x.Crumb, "Maps"));

        Assert.Equal("Arizona Highway Maps", cut.Find("h1").TextContent);
        Assert.Equal("1930-1993", cut.Find(".sub-title").TextContent);
        Assert.Equal(["Home", "Maps"], cut.FindAll(".breadcrumb li").Select(li => li.TextContent.Trim()).ToArray());
        Assert.Equal("/", cut.Find(".breadcrumb a").GetAttribute("href"));
    }

    [Fact]
    public void BreadcrumbDefaultsToTheTitle_AndCanHaveParents()
    {
        var cut = Render<PageHeader>(p => p
            .Add(x => x.Title, "1921 Peace Dollar")
            .Add(x => x.Parents, new List<(string, string)> { ("Collectibles", "/collectibles") }));

        Assert.Empty(cut.FindAll(".sub-title"));
        Assert.Equal(["Home", "Collectibles", "1921 Peace Dollar"], cut.FindAll(".breadcrumb li").Select(li => li.TextContent.Trim()).ToArray());
        Assert.Equal("/collectibles", cut.FindAll(".breadcrumb a")[1].GetAttribute("href"));
    }
}

public class SectionHeaderTests : UiTestContext
{
    [Fact]
    public void Photography_OpensWithThePageHeader()
    {
        var cut = Render<Photography>();

        Assert.Equal("Photography", cut.FindComponent<PageHeader>().Instance.Title);
    }

    [Fact]
    public void Maps_OpensWithThePageHeader()
    {
        var header = Render<MapSearch>().FindComponent<PageHeader>().Instance;

        Assert.Equal("Arizona Highway Maps", header.Title);
        Assert.Equal("Maps", header.Crumb);
    }

    [Fact]
    public void Collectibles_OpensWithThePageHeader_AndPutsSearchAboveTheGridOnPhones()
    {
        Portfolio.GetCollectiblesAsync(Arg.Any<SearchCriteria>()).Returns(new PaginatedResult<CollectibleModel>
        {
            Data = [new CollectibleModel { Id = 1, Description = "1921 Peace Dollar", CollectibleType = CollectibleType.Coin }],
            TotalRecords = 1,
            PageNumber = 1,
            PageSize = 9,
        });

        var cut = Render<Portfolio.UI.Pages.Collectibles.Collectibles>();

        Assert.Equal("Collectibles", cut.FindComponent<PageHeader>().Instance.Title);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".products > div")));
        var sidebar = cut.Find(".collectibles-sidebar");
        Assert.Contains("order-1", sidebar.ClassList);
        Assert.DoesNotContain(sidebar.ClassList, c => c.StartsWith("order-2"));
        Assert.Contains("order-2", cut.Find(".products").ParentElement!.ClassList);
        Assert.Contains("col-6", cut.Find(".products > div").ClassList); // two per row on phones
    }
}
