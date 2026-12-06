using Portfolio.Shared.Models;
using Portfolio.UI.Tests.TestHelpers;
using IndexPage = Portfolio.UI.Pages.Index;

namespace Portfolio.UI.Tests.Pages;

public class HomeSectionsTests : UiTestContext
{
    private static MapModel Map(int id, string year, string? image = null) =>
        new() { Id = id, Year = year, State = "AZ", ImageUrl = image ?? $"https://maps.test/{id}.jpg" };

    [Fact]
    public void Sections_RunCollectiblesPhotographyMapsThenResume_EachOnItsOwnFullWidthRow()
    {
        var sections = Render<IndexPage>().FindAll(".home-section");

        Assert.Equal(
            ["Collectibles", "Photography", "Maps", "Resume"],
            sections.Select(s => s.QuerySelector(".card-title")!.TextContent.Trim()).ToArray());
        Assert.All(sections, s => Assert.Equal("col-12", s.ParentElement!.ClassName));
        Assert.All(sections, s => Assert.NotNull(s.QuerySelector(".card-title i.home-section-icon")));
    }

    [Fact]
    public void EachSection_HasAButtonToItsPage()
    {
        var links = Render<IndexPage>().FindAll(".home-section a.home-section-link")
            .Select(a => (a.TextContent.Trim(), a.GetAttribute("href"))).ToArray();

        Assert.Equal(
            [("View collectibles", "/collectibles"), ("View photographs", "/photography"), ("View maps", "/maps"), ("View resume", "/resume")],
            links);
    }

    [Fact]
    public void Collectibles_ShowsCoinPhotos_ThatLinkToTheCollection()
    {
        var images = Render<IndexPage>().FindAll("#homeCollectibles .home-strip-coins a");

        Assert.Equal(IndexPage.Coins.Length, images.Count);
        Assert.All(images, a => Assert.Equal("/collectibles", a.GetAttribute("href")));
        Assert.Equal(IndexPage.Coins.Select(c => c.Src), images.Select(a => a.QuerySelector("img")!.GetAttribute("src")));
        Assert.All(images, a => Assert.False(string.IsNullOrWhiteSpace(a.QuerySelector("img")!.GetAttribute("alt"))));
    }

    [Fact]
    public void CoinImages_ExistInWwwroot()
    {
        var wwwroot = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Portfolio.UI", "wwwroot");

        Assert.All(IndexPage.Coins, c => Assert.True(File.Exists(Path.Combine(wwwroot, c.Src)), $"Missing {c.Src}"));
    }

    [Fact]
    public void Maps_WithNoMaps_ShowsNoStrip()
    {
        Portfolio.GetMapsAsync().Returns((IEnumerable<MapModel>?)null);

        var cut = Render<IndexPage>();

        Assert.Empty(cut.FindAll(".home-strip-maps"));
        Assert.NotNull(cut.Find("#homeMaps"));
    }

    [Fact]
    public void Maps_PreviewsExistingScans_FromOldestToNewest_LinkingToEachMap()
    {
        var maps = Enumerable.Range(1, 10).Select(i => Map(i, (1930 + i).ToString())).ToList();
        maps.Insert(3, Map(99, "1950", image: " ")); // no scan: skipped
        Portfolio.GetMapsAsync().Returns(maps);

        var links = Render<IndexPage>().FindAll("#homeMaps .home-strip-maps a");

        Assert.Equal(IndexPage.FeaturedMapCount, links.Count);
        Assert.Equal(["/map/1", "/map/4", "/map/7", "/map/10"], links.Select(a => a.GetAttribute("href")));
        Assert.Equal("https://maps.test/1.jpg", links[0].QuerySelector("img")!.GetAttribute("src"));
        Assert.Equal("1931", links[0].QuerySelector(".home-strip-caption")!.TextContent);
        Assert.Equal(MapModel.GetMapTitle(maps[0]), links[0].QuerySelector("img")!.GetAttribute("alt"));
    }

    [Fact]
    public void Resume_SaysSeniorSoftwareDeveloper_AcrossTheFullStack()
    {
        var resume = Render<IndexPage>().Find("#homeResume");

        var summary = resume.QuerySelector("#homeResumeSummary")!.TextContent;
        Assert.Contains("Senior Software Developer", summary);
        Assert.Contains("full stack", summary);
        Assert.Equal(IndexPage.HeadshotUrl, resume.QuerySelector("img.home-resume-photo")!.GetAttribute("src"));
    }

    [Theory]
    [InlineData(0, 4, new int[0])]
    [InlineData(3, 4, new[] { 0, 1, 2 })]
    [InlineData(4, 4, new[] { 0, 1, 2, 3 })]
    [InlineData(10, 4, new[] { 0, 3, 6, 9 })]
    [InlineData(5, 3, new[] { 0, 2, 4 })]
    [InlineData(10, 1, new[] { 0 })]
    [InlineData(10, 0, new int[0])]
    public void SpreadAcross_PicksEvenlySpacedItems_IncludingFirstAndLast(int total, int count, int[] expected)
    {
        Assert.Equal(expected, IndexPage.SpreadAcross(Enumerable.Range(0, total).ToList(), count));
    }
}
