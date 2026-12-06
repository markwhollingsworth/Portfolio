using Portfolio.Shared.Models;
using Portfolio.UI.Pages;

using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class MapSearchTests : UiTestContext
{
    private static List<MapModel> Maps(int count, string year = "1956") =>
        Enumerable.Range(1, count).Select(i => new MapModel { Id = i, Year = year, Month = "June", State = "Arizona", Description = "Highway map" }).ToList();

    /// <summary>
    /// Stands in for dbo.SearchMaps: a case-insensitive match on year, month or description.
    /// A null list simulates a failed database call.
    /// </summary>
    private IRenderedComponent<MapSearch> RenderWith(List<MapModel>? maps)
    {
        Portfolio.SearchMapsAsync(Arg.Any<string?>()).Returns(c =>
        {
            var text = c.Arg<string?>() ?? "";
            return maps?.Where(m => new[] { m.Year, m.Month, m.Description }.Any(v => v?.Contains(text, StringComparison.OrdinalIgnoreCase) == true)).ToList();
        });
        return Render<MapSearch>();
    }

    private static void Search(IRenderedComponent<MapSearch> cut, string text)
    {
        cut.Find("#mapSearchInput").Change(text);
        cut.Find("form").Submit();
    }

    private static string[] Titles(IRenderedComponent<MapSearch> cut) =>
        cut.FindAll("article h2 a").Select(a => a.TextContent.Trim()).ToArray();

    [Fact]
    public void Results_ShowTitleCaseTitles_AndArizonaSpelledOutWithItsIcon()
    {
        var cut = RenderWith([new MapModel { Id = 4, Year = "1970", State = "AZ", Description = "Casa Grande and vicinity map" }]);

        Search(cut, "1970");

        Assert.Equal(["1970 Casa Grande And Vicinity Map"], Titles(cut));
        var state = cut.Find("article .map-state");
        Assert.Equal("Arizona", state.TextContent.Trim());
        Assert.NotNull(state.QuerySelector("svg.state-icon-arizona"));
        Assert.Null(state.QuerySelector(".fa-folder"));
        Assert.Equal("1970 Casa Grande And Vicinity Map", cut.Find("article img").GetAttribute("alt"));
    }

    [Fact]
    public void BeforeSearching_ShowsPrompt()
    {
        var cut = RenderWith(Maps(3));

        Assert.Contains("Search for Arizona Highway Maps", cut.Markup);
        Assert.Empty(cut.FindAll("article"));
        Portfolio.DidNotReceive().GetMapsAsync();
        Portfolio.DidNotReceive().SearchMapsAsync(Arg.Any<string?>());
    }

    [Fact]
    public void Search_ShowsMatchingMaps_WithLinksAndCount()
    {
        var maps = Maps(2);
        maps.Add(new MapModel { Id = 9, Year = "1985", Description = "Highway map", Source = "ADOT", ImageUrl = "https://img.test/9.jpg" });
        var cut = RenderWith(maps);

        Search(cut, "1985");

        var article = Assert.Single(cut.FindAll("article"));
        Assert.Equal("/map/9", article.QuerySelector("h2 a")!.GetAttribute("href"));
        Assert.Equal("https://img.test/9.jpg", article.QuerySelector("img")!.GetAttribute("src"));
        Assert.Contains("ADOT", article.TextContent);
        Assert.Contains("map(s) found for \"1985\"", cut.Find(".alert-info").TextContent);
        Assert.Equal("1", cut.Find(".alert-info strong").TextContent);
    }

    [Fact]
    public void Search_QueriesTheDatabaseWithTheTypedText_OncePerSearch()
    {
        var cut = RenderWith(Maps(3));

        Search(cut, "1956");

        Portfolio.Received(1).SearchMapsAsync("1956");
        Assert.Equal(3, cut.FindAll("article").Count);
    }

    [Fact]
    public void ChangingPages_DoesNotQueryTheDatabaseAgain()
    {
        var cut = RenderWith(Maps(20));
        Search(cut, "1956");

        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "2").Click();

        Portfolio.Received(1).SearchMapsAsync(Arg.Any<string?>());
    }

    [Fact]
    public void MapsWithoutImage_UseFallbackThumbnail()
    {
        var cut = RenderWith(Maps(1));

        Search(cut, "1956");

        Assert.Equal("img/blog/medium/blog-1.jpg", cut.Find("article img").GetAttribute("src"));
    }

    [Fact]
    public void Search_WithNoMatches_ShowsNoResults()
    {
        var cut = RenderWith(Maps(3));

        Search(cut, "2020");

        Assert.Contains("No Results Found", cut.Markup);
        Assert.Contains("No maps were found for", cut.Markup);
        Assert.Equal("0", cut.Find(".alert-info strong").TextContent);
    }

    [Fact]
    public void BlankSearch_ShowsPromptAgain()
    {
        var cut = RenderWith(Maps(3));
        Search(cut, "1956");

        Search(cut, "  ");

        Assert.Contains("Search for Arizona Highway Maps", cut.Markup);
        Assert.Empty(cut.FindAll(".alert-info"));
    }

    [Fact]
    public void Search_WhenTheDatabaseCallFails_ShowsNoResults()
    {
        var cut = RenderWith(null);

        Search(cut, "1956");

        Assert.Contains("No Results Found", cut.Markup);
    }

    [Theory]
    [InlineData("1930s Maps", "193")]
    [InlineData("1940s Maps", "194")]
    [InlineData("1950s Maps", "195")]
    [InlineData("1960s Maps", "196")]
    [InlineData("1970s Maps", "197")]
    [InlineData("1980s Maps", "198")]
    [InlineData("1990s Maps", "199")]
    public void QuickSearch_SearchesByDecadePrefix_AndFillsTheSearchBox(string button, string expected)
    {
        var cut = RenderWith(Maps(1, year: expected + "5"));

        cut.FindAll("button").Single(b => b.TextContent == button).Click();

        Assert.Single(cut.FindAll("article"));
        Assert.Equal(expected, cut.Find("#mapSearchInput").GetAttribute("value"));
        Assert.Contains($"found for \"{expected}\"", cut.Markup);
    }

    [Fact]
    public void Results_ArePagedEightAtATime()
    {
        var cut = RenderWith(Maps(20));

        Search(cut, "1956");

        Assert.Equal(8, cut.FindAll("article").Count);
        Assert.Equal(["1", "2", "3"], cut.FindAll(".pagination a.page-link").Select(a => a.TextContent).ToArray());
        Assert.Empty(cut.FindAll(".pagination button i.fa-angle-left"));
        Assert.NotEmpty(cut.FindAll(".pagination button i.fa-angle-right"));
    }

    [Fact]
    public void Pagination_IsHidden_ForOnePage()
    {
        var cut = RenderWith(Maps(8));

        Search(cut, "1956");

        Assert.Empty(cut.FindAll(".pagination"));
    }

    [Fact]
    public void ChangingPages_ShowsTheRightSlice()
    {
        var cut = RenderWith(Maps(20));
        Search(cut, "1956");

        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "3").Click();
        Assert.Equal(4, cut.FindAll("article").Count);
        Assert.Empty(cut.FindAll(".pagination button i.fa-angle-right"));

        cut.Find(".pagination button i.fa-angle-left").ParentElement!.Click();
        Assert.Equal(8, cut.FindAll("article").Count);
        Assert.Contains("active", cut.FindAll(".pagination .page-item").Single(li => li.TextContent.Trim() == "2").ClassName);

        cut.Find(".pagination button i.fa-angle-right").ParentElement!.Click();
        Assert.Contains("active", cut.FindAll(".pagination .page-item").Single(li => li.TextContent.Trim() == "3").ClassName);
    }

    [Fact]
    public void ManyPages_ShowAWindowOfFiveAroundTheCurrentPage()
    {
        var cut = RenderWith(Maps(8 * 10));
        Search(cut, "1956");

        Assert.Equal(["1", "2", "3"], PageNumbers(cut));

        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "3").Click();
        Assert.Equal(["1", "2", "3", "4", "5"], PageNumbers(cut));

        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "5").Click();
        Assert.Equal(["3", "4", "5", "6", "7"], PageNumbers(cut));
    }

    [Fact]
    public void NewSearch_ResetsToFirstPage()
    {
        var cut = RenderWith(Maps(20));
        Search(cut, "1956");
        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "3").Click();

        Search(cut, "june");

        Assert.Equal(8, cut.FindAll("article").Count);
        Assert.Contains("active", cut.FindAll(".pagination .page-item").Single(li => li.TextContent.Trim() == "1").ClassName);
    }

    [Fact]
    public void ChangingPage_ScrollsToTop_ButSearchingDoesNot()
    {
        var cut = RenderWith(Maps(20));
        Search(cut, "1956");
        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier == "scrollTo");

        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "2").Click();
        cut.Find(".pagination button i.fa-angle-right").ParentElement!.Click();

        var scrolls = JSInterop.Invocations.Where(i => i.Identifier == "scrollTo").ToList();
        Assert.Equal(2, scrolls.Count);
        Assert.All(scrolls, s => Assert.Equal(new object?[] { 0, 0 }, s.Arguments));
    }

    [Fact]
    public void ScrollFailure_DoesNotBreakPaging()
    {
        JSInterop.SetupVoid("scrollTo", _ => true).SetException(new Microsoft.JSInterop.JSException("no window"));
        var cut = RenderWith(Maps(20));
        Search(cut, "1956");

        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "2").Click();
        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "3").Click();

        Assert.Contains("active", cut.FindAll(".pagination .page-item").Single(li => li.TextContent.Trim() == "3").ClassName);
    }

    private static string[] PageNumbers(IRenderedComponent<MapSearch> cut) =>
        cut.FindAll(".pagination a.page-link").Select(a => a.TextContent).ToArray();
}
