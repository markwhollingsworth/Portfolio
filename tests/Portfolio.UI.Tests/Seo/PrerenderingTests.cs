using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.UI.Pages;
using Portfolio.UI.Tests.TestHelpers;
using IndexPage = Portfolio.UI.Pages.Index;
using MapPage = Portfolio.UI.Pages.Map;

namespace Portfolio.UI.Tests.Seo;

/// <summary>
/// Requests pages the way a search engine does (one GET, no JavaScript) and checks the HTML that comes back
/// already holds the page's content, title, description and canonical address.
/// </summary>
public class PrerenderingTests : IDisposable
{
    private readonly TestSite _site = new();

    public void Dispose() => _site.Dispose();

    private async Task<(HttpResponseMessage Response, IDocument Document)> GetAsync(string path)
    {
        var response = await _site.Client().GetAsync(path);
        var document = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());
        return (response, document);
    }

    private static string? Meta(IDocument document, string selector) => document.QuerySelector(selector)?.GetAttribute("content");

    private static void HasOneTitleAndDescription(IDocument document)
    {
        Assert.Single(document.Head!.QuerySelectorAll("title"));
        Assert.Single(document.Head!.QuerySelectorAll("meta[name=description]"));
    }

    [Fact]
    public async Task Home_IsRenderedOnTheServer_WithItsTitleDescriptionAndCanonicalAddress()
    {
        var (response, document) = await GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Hi, I'm Mark.", document.QuerySelector("#homeGreeting")?.TextContent);
        Assert.Equal("Mark Hollingsworth | Software Developer, Coin Collector and Photographer", document.Title);
        Assert.Equal(IndexPage.Description, Meta(document, "meta[name=description]"));
        Assert.Equal("http://localhost/", document.QuerySelector("link[rel=canonical]")?.GetAttribute("href"));
        Assert.Equal(document.Title, Meta(document, "meta[property='og:title']"));
        HasOneTitleAndDescription(document);
    }

    [Theory]
    [InlineData("/maps", "Historical Arizona Highway Maps, 1930 to 1993 | Mark Hollingsworth", "http://localhost/maps")]
    [InlineData("/MAPS/", "Historical Arizona Highway Maps, 1930 to 1993 | Mark Hollingsworth", "http://localhost/maps")]
    [InlineData("/collectibles", "Coin Collection | Mark Hollingsworth", "http://localhost/collectibles")]
    [InlineData("/photography", "Photography | Mark Hollingsworth", "http://localhost/photography")]
    [InlineData("/resume", "Resume | Mark Hollingsworth", "http://localhost/resume")]
    public async Task EachSection_HasItsOwnTitleDescriptionAndCanonicalAddress(string path, string title, string canonical)
    {
        var (response, document) = await GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(title, document.Title);
        var description = Meta(document, "meta[name=description]");
        Assert.False(string.IsNullOrWhiteSpace(description));
        Assert.True(description!.Length <= SeoHead.MaxDescriptionLength, description);
        Assert.Equal(canonical, document.QuerySelector("link[rel=canonical]")?.GetAttribute("href"));
        HasOneTitleAndDescription(document);
    }

    [Fact]
    public async Task Resume_ContentIsInTheHtml()
    {
        var (_, document) = await GetAsync("/resume");

        Assert.Contains("Brinks Home Security", document.Body!.TextContent);
    }

    [Fact]
    public async Task Collectibles_FirstPageIsInTheHtml_AndHandedToTheLiveRender()
    {
        _site.Portfolio.GetCollectiblesAsync(Arg.Any<SearchCriteria>()).Returns(new PaginatedResult<CollectibleModel>
        {
            Data = [new CollectibleModel { Id = 201, Description = "1878 CC Morgan Silver Dollar Good+" }],
            PageNumber = 1,
            PageSize = 9,
            TotalRecords = 1,
        });

        var response = await _site.Client().GetAsync("/collectibles");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("1878 CC Morgan Silver Dollar Good+", new HtmlParser().ParseDocument(html).Body!.TextContent);
        Assert.Contains("<!--Blazor-Server-Component-State:", html); // the loaded page, so the live render doesn't read it again
        await _site.Portfolio.Received(1).GetCollectiblesAsync(Arg.Any<SearchCriteria>());
    }

    [Fact]
    public async Task Map_HasItsOwnTitleDescriptionAndPreviewImage()
    {
        var map = new MapModel { Id = 12, Year = "1956", State = "AZ", Description = "Highway map", Source = "ADOT", Url = "https://maps.test/12", ImageUrl = "https://maps.test/12.jpg" };
        _site.Portfolio.GetMapByIdAsync(12).Returns(map);

        var (response, document) = await GetAsync("/map/12");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal($"{MapModel.GetMapTitle(map)} | Mark Hollingsworth", document.Title);
        Assert.StartsWith("1956 Highway Map, a historical Arizona highway map from ADOT.", Meta(document, "meta[name=description]"));
        Assert.Equal("http://localhost/map/12", document.QuerySelector("link[rel=canonical]")?.GetAttribute("href"));
        Assert.Equal("https://maps.test/12.jpg", Meta(document, "meta[property='og:image']"));
        HasOneTitleAndDescription(document);
    }

    [Fact]
    public async Task Collectible_HasItsOwnTitleAndDescription()
    {
        _site.Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(new CollectibleModel
        {
            Id = 5, Description = "1921 Peace Dollar", MintId = 1, DenominationId = 6, GradingCompanyId = 2, IsForSale = true, ListPrice = 45.5m, Quantity = 1,
        });
        _site.Portfolio.GetMintByIdAsync(1).Returns(new MintModel { Id = 1, Name = "Philadelphia", Abbreviation = "P" });
        _site.Portfolio.GetDenominationByIdAsync(6).Returns(new DenominationModel { Id = 6, Description = "Dollar" });
        _site.Portfolio.GetGradingCompanyByIdAsync(2).Returns(new GradingCompanyModel { Id = 2, Abbreviation = "PCGS", Description = "PCGS" });
        _site.Portfolio.GetCollectibleImagesAsync(5).Returns(new List<string> { "https://images.test/5.jpg" });

        var (response, document) = await GetAsync("/collectible/1/5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("1921 Peace Dollar | Mark Hollingsworth", document.Title);
        Assert.Equal(
            "1921 Peace Dollar: a dollar, from the Philadelphia mint, certified by PCGS, in Mark Hollingsworth's coin collection. For sale at $45.50.",
            Meta(document, "meta[name=description]"));
        Assert.Equal("http://localhost/collectible/1/5", document.QuerySelector("link[rel=canonical]")?.GetAttribute("href"));
        Assert.Equal("https://images.test/5.jpg", Meta(document, "meta[property='og:image']"));
        HasOneTitleAndDescription(document);
    }

    [Theory]
    [InlineData("/no-such-page")]
    [InlineData("/map/999")]
    public async Task NotFound_Is404_AndAsksSearchEnginesNotToListIt(string path)
    {
        var (response, document) = await GetAsync(path);

        Assert.Equal(path == "/map/999" ? HttpStatusCode.OK : HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Not Found", document.Title);
        Assert.Equal("noindex", Meta(document, "meta[name=robots]"));
        Assert.Null(document.QuerySelector("link[rel=canonical]"));
    }

    [Fact]
    public async Task OldAboutAddress_IsARealRedirect_ToTheResume()
    {
        var response = await _site.Client().GetAsync("/about");

        Assert.True((int)response.StatusCode is >= 300 and < 400, $"Got {response.StatusCode}");
        Assert.Equal("/resume", response.Headers.Location?.OriginalString.Replace("http://localhost", ""));
    }

    [Fact]
    public async Task OwnerPages_RedirectSignedOutVisitorsToSignIn()
    {
        var response = await _site.Client().GetAsync("/photography/manage");

        Assert.True((int)response.StatusCode is >= 300 and < 400, $"Got {response.StatusCode}");
        Assert.Contains("/account/signin", response.Headers.Location?.OriginalString);
    }
}

public class SeoHeadTests : BunitContext
{
    [Theory]
    [InlineData("Resume", "Resume | Mark Hollingsworth")]
    [InlineData("Mark Hollingsworth | Home", "Mark Hollingsworth | Home")]
    [InlineData("", "Mark Hollingsworth")]
    public void FormatTitle_AddsTheSiteName_Once(string title, string expected)
    {
        Assert.Equal(expected, SeoHead.FormatTitle(title));
    }

    [Fact]
    public void Shorten_KeepsShortTextAndCollapsesWhitespace()
    {
        Assert.Equal("Old maps and coins.", SeoHead.Shorten("  Old   maps\nand coins. "));
        Assert.Equal(string.Empty, SeoHead.Shorten(null));
    }

    [Fact]
    public void Shorten_CutsLongTextAtAWord_WithAnEllipsis()
    {
        var text = string.Join(' ', Enumerable.Repeat("highway", 40));

        var shortened = SeoHead.Shorten(text);

        Assert.True(shortened.Length <= SeoHead.MaxDescriptionLength);
        Assert.EndsWith("highway…", shortened);
    }

}

public class SearchDescriptionTests
{
    [Fact]
    public void Collectible_ListsWhatIsKnown()
    {
        var coin = new CollectibleModel { Id = 1, Description = "1888-O Morgan Dollar." };

        Assert.Equal("1888-O Morgan Dollar, in Mark Hollingsworth's coin collection.", Item.DescribeForSearch(coin, null, null, null));
        Assert.Equal(
            "1888-O Morgan Dollar: from the New Orleans mint, in Mark Hollingsworth's coin collection.",
            Item.DescribeForSearch(coin, new MintModel { Name = "New Orleans" }, null, null));
        Assert.Equal(string.Empty, Item.DescribeForSearch(null, null, null, null));
    }

    [Fact]
    public void Collectible_ShowsThePrice_OnlyWhenForSale()
    {
        var coin = new CollectibleModel { Id = 1, Description = "Wheat cent", ListPrice = 2m };

        Assert.DoesNotContain("For sale", Item.DescribeForSearch(coin, null, null, null));
        coin.IsForSale = true;
        Assert.EndsWith("For sale at $2.00.", Item.DescribeForSearch(coin, null, null, null));
    }

    [Fact]
    public void Map_NamesTheMapItsStateAndSource()
    {
        var map = new MapModel { Id = 1, Year = "1970", State = "AZ", Description = "Casa Grande and vicinity", Source = " Library " };

        var description = MapPage.SeoDescription(map);

        Assert.StartsWith("1970 Casa Grande And Vicinity, a historical Arizona highway map from Library. ", description);
        Assert.EndsWith(MapModel.GetMapDescription(map), description);
    }
}

public class PrerenderedDataTests : BunitContext
{
    [Fact]
    public async Task UsesWhatTheServerRenderSaved_InsteadOfLoadingAgain()
    {
        var state = AddBunitPersistentComponentState();
        state.Persist("maps", new List<int> { 1, 2 });
        using var data = new PrerenderedData(Services.GetRequiredService<Microsoft.AspNetCore.Components.PersistentComponentState>());
        var loads = 0;

        var value = await data.LoadAsync("maps", () => { loads++; return Task.FromResult(new List<int> { 9 }); });

        Assert.Equal([1, 2], value);
        Assert.Equal(0, loads);
    }

    [Fact]
    public async Task LoadsWhenNothingWasSaved_AndSavesItForTheLiveRender()
    {
        var state = AddBunitPersistentComponentState();
        var persistent = Services.GetRequiredService<Microsoft.AspNetCore.Components.PersistentComponentState>();
        using var data = new PrerenderedData(persistent);

        var value = await data.LoadAsync("maps", () => Task.FromResult(new List<int> { 7 }));
        state.TriggerOnPersisting();

        Assert.Equal([7], value);
        Assert.True(persistent.TryTakeFromJson<List<int>>("maps", out var saved));
        Assert.Equal([7], saved);
    }
}
