using Microsoft.JSInterop;
using Portfolio.Shared.Models;
using Portfolio.UI.Components;
using Portfolio.UI.Pages;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class MapTests : UiTestContext
{
    private static MapModel Map(string? url = "https://maps.test/1956") =>
        new() { Id = 3, Month = " June ", Year = "1956", State = "Arizona", Description = "Highway map", Url = url };

    [Fact]
    public void ShowsLoadingIndicator_WhileMapLoads()
    {
        Portfolio.GetMapByIdAsync(3).Returns(new TaskCompletionSource<MapModel?>().Task);

        var cut = Render<Map>(p => p.Add(x => x.Id, 3));

        Assert.Equal("Loading map…", cut.FindComponent<LoadingIndicator>().Instance.Text);
    }

    [Fact]
    public void ShowsInvalidUrlMessage_WhenMapHasNoUrl()
    {
        Portfolio.GetMapByIdAsync(3).Returns(Map(url: " "));

        var cut = Render<Map>(p => p.Add(x => x.Id, 3));

        Assert.Contains("Map url is invalid.", cut.Markup);
        Assert.Empty(cut.FindComponents<MapComponent>());
    }

    [Fact]
    public void RendersMapComponent_ForAValidMap()
    {
        var map = Map();
        Portfolio.GetMapByIdAsync(3).Returns(map);

        var cut = Render<Map>(p => p.Add(x => x.Id, 3));

        Assert.Same(map, cut.FindComponent<MapComponent>().Instance.Map);
    }
}

public class MapComponentTests : UiTestContext
{
    private static MapModel Map(string? url = "https://maps.test/1956") =>
        new() { Id = 3, Month = " June ", Year = "1956 ", State = "Arizona", Description = "Highway map", Url = url };

    [Fact]
    public void Heading_CombinesTrimmedMonthYearStateAndDescription_InTitleCase()
    {
        var cut = Render<MapComponent>(p => p.Add(x => x.Map, Map()));

        Assert.Equal("June 1956 Arizona Highway Map", cut.Find("h1").TextContent);
    }

    [Fact]
    public void Heading_SpellsOutTheState_AndSkipsAMissingMonth()
    {
        var map = new MapModel { Id = 5, Year = "1970", State = "AZ", Description = "Casa Grande and vicinity map", Url = "https://maps.test/1970" };

        var cut = Render<MapComponent>(p => p.Add(x => x.Map, map));

        Assert.Equal("1970 Arizona Casa Grande And Vicinity Map", cut.Find("h1").TextContent);
    }

    [Fact]
    public void PostMeta_ShowsArizonaIconAndName_InsteadOfPlaceholderCategories()
    {
        var map = Map();
        map.State = "AZ";

        var cut = Render<MapComponent>(p => p.Add(x => x.Map, map));

        var state = cut.Find(".post-meta .map-state");
        Assert.Equal("Arizona", state.TextContent.Trim());
        Assert.NotNull(state.QuerySelector("svg.state-icon-arizona"));
        Assert.DoesNotContain("Lifestyle", cut.Markup);
        Assert.Empty(cut.FindAll(".post-meta .fa-folder"));
    }

    [Theory]
    [InlineData("First paragraph.\r\n\r\nSecond paragraph.")]
    [InlineData("First paragraph.\n\nSecond paragraph.")]
    [InlineData("  First paragraph.\n \n\n Second paragraph.  \n")]
    public void LongDescription_RendersOneParagraphPerBlankLineSeparatedBlock(string text)
    {
        var map = Map();
        map.LongDescription = text;

        var cut = Render<MapComponent>(p => p.Add(x => x.Map, map));

        Assert.Equal(["First paragraph.", "Second paragraph."], cut.FindAll(".post-content > p").Select(p => p.TextContent).ToArray());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void MissingLongDescription_RendersNoParagraphs(string? text)
    {
        var map = Map();
        map.LongDescription = text;

        var cut = Render<MapComponent>(p => p.Add(x => x.Map, map));

        Assert.Empty(cut.FindAll(".post-content > p"));
    }

    [Fact]
    public void LoadsZoomify_WithTheMapUrl()
    {
        var cut = Render<MapComponent>(p => p.Add(x => x.Map, Map()));

        Eventually.True(() => JSInterop.Invocations.Any(i => i.Identifier == "interop.loadZoomify"));

        var call = Assert.Single(JSInterop.Invocations, i => i.Identifier == "interop.loadZoomify");
        Assert.Equal("https://maps.test/1956", call.Arguments[0]);
        Assert.NotNull(cut.Find("h1"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void DoesNotLoadZoomify_WithoutAUrl(string? url)
    {
        var cut = Render<MapComponent>(p => p.Add(x => x.Map, Map(url)));

        Assert.Empty(JSInterop.Invocations);
        Assert.Contains("Highway Map", cut.Markup);
    }

    [Fact]
    public void RetriesZoomifyThreeTimes_ThenGivesUpWithoutThrowing()
    {
        JSInterop.SetupVoid("interop.loadZoomify", _ => true).SetException(new JSException("Zoomify not ready"));

        var cut = Render<MapComponent>(p => p.Add(x => x.Map, Map()));

        Eventually.True(() => JSInterop.Invocations.Count(i => i.Identifier == "interop.loadZoomify") == 3);
        Assert.Contains("Highway Map", cut.Markup);
    }

    [Fact]
    public void NewMapParameter_IsAccepted_AfterLoad()
    {
        var cut = Render<MapComponent>(p => p.Add(x => x.Map, Map()));
        Eventually.True(() => JSInterop.Invocations.Any(i => i.Identifier == "interop.loadZoomify"));

        cut.Render(p => p.Add(x => x.Map, new MapModel { Id = 4, Year = "1971", Url = "https://maps.test/1971" }));

        Assert.Contains("1971", cut.Find("h1").TextContent);
    }
}

public class StateIconTests : BunitContext
{
    [Theory]
    [InlineData("AZ")]
    [InlineData("Arizona")]
    public void ArizonaMaps_GetTheArizonaOutline(string state)
    {
        var cut = Render<StateIcon>(p => p.Add(x => x.State, state));

        var svg = cut.Find("svg.state-icon-arizona");
        Assert.Equal("true", svg.GetAttribute("aria-hidden"));
        Assert.NotNull(svg.QuerySelector("polygon"));
        Assert.Empty(cut.FindAll(".fa-folder"));
    }

    [Theory]
    [InlineData("NM")]
    [InlineData(null)]
    public void OtherStates_KeepTheFolderIcon(string? state)
    {
        var cut = Render<StateIcon>(p => p.Add(x => x.State, state));

        Assert.NotNull(cut.Find("i.fa-folder"));
        Assert.Empty(cut.FindAll("svg"));
    }
}
