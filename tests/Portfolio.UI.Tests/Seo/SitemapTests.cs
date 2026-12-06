using System.Globalization;
using System.Net;
using System.Xml.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Shared.Models;
using Portfolio.UI.Routing;
using Portfolio.UI.Seo;
using Portfolio.UI.Services;

namespace Portfolio.UI.Tests.Seo;

public class SitemapTests
{
    private static readonly PageRoutes Routes = new(typeof(Portfolio.UI.Pages.App).Assembly);

    private static MapModel Map(int id) => new() { Id = id, Year = "1950" };

    private static CollectibleModel Coin(int id) => new() { Id = id, Description = $"Coin {id}" };

    [Fact]
    public void Entries_ListTheSections_ThenEveryMap_ThenEveryCoin()
    {
        var entries = Sitemap.Entries([Map(12), Map(3), Map(12), Map(0)], [Coin(7), Coin(2), Coin(-1)]);

        Assert.Equal(
            ["/", "/maps", "/collectibles", "/photography", "/resume", "/map/3", "/map/12", "/collectible/1/2", "/collectible/1/7"],
            entries.Select(e => e.Path));
    }

    [Fact]
    public void Entries_StillListTheSections_WhenTheDatabaseCouldNotBeRead()
    {
        Assert.Equal(Sitemap.Pages, Sitemap.Entries(null, null));
    }

    [Fact]
    public void EveryListedAddress_IsARealPage()
    {
        var entries = Sitemap.Entries([Map(1)], [Coin(1)]);

        Assert.All(entries, e => Assert.True(Routes.IsKnown(e.Path), $"{e.Path} is not a page"));
    }

    [Fact]
    public void OwnerOnlyPages_AreNeverListed_AndAreKeptOutOfSearch()
    {
        var paths = Sitemap.Entries([Map(1)], [Coin(1)]).Select(e => e.Path).ToList();

        Assert.DoesNotContain(paths, p => Sitemap.Disallowed.Any(d => p.StartsWith(d, StringComparison.OrdinalIgnoreCase)));
        foreach (var ownerPage in new[] { "/collectible/add", "/collectible/edit/5", "/photography/manage", "/photography/edit/abc", "/currency/add", "/stamp/add" })
        {
            Assert.True(Routes.IsKnown(ownerPage));
            Assert.Contains(Sitemap.Disallowed, d => ownerPage.StartsWith(d, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void ToXml_IsAValidSitemap_WithAbsoluteAddresses()
    {
        var xml = Sitemap.ToXml("https://example.test/", [new("/", "weekly", 1.0m), new("/map/3", "yearly", 0.6m)]);

        var document = XDocument.Parse(xml);
        Assert.Equal(Sitemap.Namespace + "urlset", document.Root!.Name);
        var urls = document.Root.Elements(Sitemap.Namespace + "url").ToList();
        Assert.Equal(["https://example.test/", "https://example.test/map/3"], urls.Select(u => u.Element(Sitemap.Namespace + "loc")!.Value));
        Assert.Equal(["weekly", "yearly"], urls.Select(u => u.Element(Sitemap.Namespace + "changefreq")!.Value));
        Assert.Equal(["1.0", "0.6"], urls.Select(u => u.Element(Sitemap.Namespace + "priority")!.Value));
        Assert.StartsWith("<?xml version=\"1.0\" encoding=\"utf-8\"?>", xml);
    }

    [Fact]
    public void ToXml_WritesPriorities_WithAFullStop_WhateverTheServersCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            Assert.Contains("<priority>0.5</priority>", Sitemap.ToXml("https://example.test", [new("/x", "monthly", 0.5m)]));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void ToXml_EscapesAddresses()
    {
        var xml = Sitemap.ToXml("https://example.test", [new("/a?b=1&c=2", "monthly", 0.5m)]);

        Assert.Contains("<loc>https://example.test/a?b=1&amp;c=2</loc>", xml);
    }

    [Fact]
    public void Robots_AllowsEverythingButOwnerPages_AndPointsToTheSitemap()
    {
        var robots = Sitemap.Robots("https://example.test/");

        Assert.StartsWith("User-agent: *\n", robots);
        Assert.All(Sitemap.Disallowed, d => Assert.Contains($"Disallow: {d}\n", robots));
        Assert.DoesNotContain("Disallow: /\n", robots);
        Assert.EndsWith("Sitemap: https://example.test/sitemap.xml\n", robots);
    }
}

/// <summary>Requests /sitemap.xml and /robots.txt through the real pipeline.</summary>
public class SeoEndpointTests
{
    private readonly IPortfolioService _portfolio = Substitute.For<IPortfolioService>();

    private WebApplicationFactory<Program> App() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureTestServices(services => services.AddSingleton(_portfolio));
        });

    [Fact]
    public async Task Sitemap_ListsEveryMapAndCoin_AtTheAddressTheSiteWasReachedAt()
    {
        _portfolio.GetMapsAsync().Returns(new List<MapModel> { new() { Id = 12 }, new() { Id = 4 } });
        _portfolio.GetAllCollectiblesAsync().Returns(new List<CollectibleModel> { new() { Id = 9, Description = "Peace dollar" } });
        using var app = App();

        var response = await app.CreateClient().GetAsync("/sitemap.xml");
        var locs = XDocument.Parse(await response.Content.ReadAsStringAsync()).Descendants(Sitemap.Namespace + "loc").Select(l => l.Value).ToList();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/xml", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(SeoEndpoints.CacheControl, response.Headers.CacheControl?.ToString());
        Assert.Contains("http://localhost/", locs);
        Assert.Contains("http://localhost/map/4", locs);
        Assert.Contains("http://localhost/map/12", locs);
        Assert.Contains("http://localhost/collectible/1/9", locs);
    }

    [Fact]
    public async Task Sitemap_StillListsTheSections_WhenTheDatabaseFails()
    {
        _portfolio.GetMapsAsync().Returns<IEnumerable<MapModel>?>(_ => throw new InvalidOperationException("db down"));
        _portfolio.GetAllCollectiblesAsync().Returns<IEnumerable<CollectibleModel>?>(_ => throw new InvalidOperationException("db down"));
        using var app = App();

        var response = await app.CreateClient().GetAsync("/sitemap.xml");
        var locs = XDocument.Parse(await response.Content.ReadAsStringAsync()).Descendants(Sitemap.Namespace + "loc").Select(l => l.Value);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(Sitemap.Pages.Select(p => "http://localhost" + p.Path), locs);
    }

    [Fact]
    public async Task Robots_IsPlainText_AndPointsToTheSitemap()
    {
        using var app = App();

        var response = await app.CreateClient().GetAsync("/robots.txt");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Sitemap: http://localhost/sitemap.xml", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task EveryPage_TellsSearchEnginesWhereTheSitemapIs_AndDescribesTheSite()
    {
        using var app = App();

        var html = await app.CreateClient().GetStringAsync("/");

        Assert.Contains("<link rel=\"sitemap\" type=\"application/xml\" title=\"Sitemap\" href=\"/sitemap.xml\" />", html);
        Assert.Contains("<meta name=\"description\" content=\"Mark Hollingsworth: senior software developer", html);
    }
}
