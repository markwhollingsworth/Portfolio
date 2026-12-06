using System.Text;
using System.Xml;
using System.Xml.Linq;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;

namespace Portfolio.UI.Seo;

/// <summary>One address in the sitemap, relative to the site root.</summary>
public sealed record SitemapEntry(string Path, string ChangeFrequency, decimal Priority);

/// <summary>
/// Builds /sitemap.xml and /robots.txt so search engines can find every public page, including each map
/// and collectible, which are only reachable through search and paging on the site itself.
/// </summary>
public static class Sitemap
{
    public const string SitemapPath = "/sitemap.xml";
    public const string RobotsPath = "/robots.txt";

    public static readonly XNamespace Namespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    /// <summary>The site's sections, in the order they appear in the navigation.</summary>
    public static readonly IReadOnlyList<SitemapEntry> Pages =
    [
        new("/", "weekly", 1.0m),
        new("/maps", "monthly", 0.9m),
        new("/collectibles", "weekly", 0.9m),
        new("/photography", "weekly", 0.9m),
        new("/resume", "monthly", 0.8m),
    ];

    /// <summary>Owner-only pages and sign-in addresses that search engines have no reason to crawl.</summary>
    public static readonly IReadOnlyList<string> Disallowed =
    [
        "/account/",
        "/collectible/add",
        "/collectible/edit/",
        "/currency/add",
        "/stamp/add",
        "/photography/manage",
        "/photography/edit/",
    ];

    /// <summary>The sections, then every map and every coin. Missing lists (the database couldn't be read) are skipped.</summary>
    public static IReadOnlyList<SitemapEntry> Entries(IEnumerable<MapModel>? maps, IEnumerable<CollectibleModel>? collectibles)
    {
        var entries = new List<SitemapEntry>(Pages);

        entries.AddRange((maps ?? [])
            .Where(m => m.Id > 0)
            .Select(m => m.Id)
            .Distinct()
            .Order()
            .Select(id => new SitemapEntry(MapModel.GetMapLink(id), "yearly", 0.6m)));

        entries.AddRange((collectibles ?? [])
            .Where(c => c.Id > 0)
            .Select(c => c.Id)
            .Distinct()
            .Order()
            .Select(id => new SitemapEntry($"/collectible/{(int)CollectibleType.Coin}/{id}", "monthly", 0.5m)));

        return entries;
    }

    /// <summary>The sitemap document, with each path made absolute against <paramref name="baseUrl"/>.</summary>
    public static string ToXml(string baseUrl, IEnumerable<SitemapEntry> entries)
    {
        var root = baseUrl.TrimEnd('/');
        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(Namespace + "urlset",
                entries.Select(e => new XElement(Namespace + "url",
                    new XElement(Namespace + "loc", root + e.Path),
                    new XElement(Namespace + "changefreq", e.ChangeFrequency),
                    new XElement(Namespace + "priority", e.Priority.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture))))));

        var builder = new StringBuilder();
        using (var writer = XmlWriter.Create(new Utf8StringWriter(builder), new XmlWriterSettings { Indent = true }))
        {
            document.Save(writer);
        }

        return builder.ToString();
    }

    /// <summary>robots.txt: everything is crawlable except the owner's pages, and the sitemap's address is given.</summary>
    public static string Robots(string baseUrl)
    {
        var text = new StringBuilder("User-agent: *\n");
        foreach (var path in Disallowed)
            text.Append("Disallow: ").Append(path).Append('\n');

        text.Append('\n').Append("Sitemap: ").Append(baseUrl.TrimEnd('/')).Append(SitemapPath).Append('\n');
        return text.ToString();
    }

    /// <summary>The address the site was reached at, so the sitemap works on any host name.</summary>
    public static string BaseUrl(HttpRequest request) => $"{request.Scheme}://{request.Host}{request.PathBase}";

    /// <summary>Lets the XML declaration say utf-8, matching the response's encoding.</summary>
    private sealed class Utf8StringWriter(StringBuilder builder) : StringWriter(builder)
    {
        public override Encoding Encoding => Encoding.UTF8;
    }
}
