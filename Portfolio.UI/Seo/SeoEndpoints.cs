using Portfolio.UI.Services;

namespace Portfolio.UI.Seo;

public static class SeoEndpoints
{
    /// <summary>How long browsers and crawlers may reuse the sitemap and robots.txt.</summary>
    public const string CacheControl = "public, max-age=3600";

    public static void MapSeoEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet(Sitemap.SitemapPath, async (HttpContext context, IPortfolioService portfolio, ILoggerFactory loggers) =>
        {
            var logger = loggers.CreateLogger(typeof(SeoEndpoints));
            var maps = LoadAsync(() => portfolio.GetMapsAsync(), logger, "maps");
            var collectibles = LoadAsync(() => portfolio.GetAllCollectiblesAsync(), logger, "collectibles");

            var xml = Sitemap.ToXml(Sitemap.BaseUrl(context.Request), Sitemap.Entries(await maps, await collectibles));

            context.Response.Headers.CacheControl = CacheControl;
            return Results.Text(xml, "application/xml; charset=utf-8");
        });

        app.MapGet(Sitemap.RobotsPath, (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = CacheControl;
            return Results.Text(Sitemap.Robots(Sitemap.BaseUrl(context.Request)), "text/plain; charset=utf-8");
        });
    }

    /// <summary>A list for the sitemap, or null if it can't be read, so the sections are still listed.</summary>
    private static async Task<IEnumerable<T>?> LoadAsync<T>(Func<Task<IEnumerable<T>?>> load, ILogger logger, string what)
    {
        try
        {
            return await load();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "The sitemap couldn't list the {What}", what);
            return null;
        }
    }
}
