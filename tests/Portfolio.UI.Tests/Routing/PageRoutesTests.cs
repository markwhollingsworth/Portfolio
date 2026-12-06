using Portfolio.UI.Pages;
using Portfolio.UI.Routing;

namespace Portfolio.UI.Tests.Routing;

public class PageRoutesTests
{
    private static readonly PageRoutes SiteRoutes = new(typeof(App).Assembly);

    [Theory]
    [InlineData("/")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("/maps")]
    [InlineData("/Maps/")]
    [InlineData("/map/199")]
    [InlineData("/map/-1")]
    [InlineData("/collectibles")]
    [InlineData("/collectible/1/5")]
    [InlineData("/collectible/add")]
    [InlineData("/currency/add")]
    [InlineData("/stamp/add")]
    [InlineData("/photography")]
    [InlineData("/photography/manage")]
    [InlineData("/resume")]
    [InlineData("/about")]
    public void EveryPageOfTheSite_IsKnown(string? path)
    {
        Assert.True(SiteRoutes.IsKnown(path));
    }

    [Theory]
    [InlineData("/no-such-page")]
    [InlineData("/maps/extra")]
    [InlineData("/map")]
    [InlineData("/map/abc")]
    [InlineData("/map/99999999999")] // too big for an int
    [InlineData("/map/1/2")]
    [InlineData("/collectible/1")]
    [InlineData("/collectible/coin/5")]
    [InlineData("/Error")] // a Razor page, not a Blazor page; it never reaches the host page
    public void AnythingElse_IsUnknown(string path)
    {
        Assert.False(SiteRoutes.IsKnown(path));
    }

    [Theory]
    [InlineData("/docs", true)]
    [InlineData("/docs/a/b/c", true)]
    [InlineData("/doc", false)]
    public void CatchAllParameters_TakeTheRestOfThePath(string path, bool expected)
    {
        Assert.Equal(expected, new PageRoutes(["/docs/{*rest}"]).IsKnown(path));
    }

    [Theory]
    [InlineData("/page", true)]
    [InlineData("/page/3", true)]
    [InlineData("/page/x", false)]
    [InlineData("/page/3/4", false)]
    public void OptionalParameters_MayBeLeftOut(string path, bool expected)
    {
        Assert.Equal(expected, new PageRoutes(["/page/{Number:int?}"]).IsKnown(path));
    }

    [Theory]
    [InlineData("/item/3fa85f64-5717-4562-b3fc-2c963f66afa6", true)]
    [InlineData("/item/not-a-guid", false)]
    [InlineData("/flag/true", true)]
    [InlineData("/flag/maybe", false)]
    [InlineData("/odd/anything", true)] // unknown constraint: left to the router
    public void Constraints_AreChecked(string path, bool expected)
    {
        Assert.Equal(expected, new PageRoutes(["/item/{Id:guid}", "/flag/{On:bool}", "/odd/{X:customthing}"]).IsKnown(path));
    }

    [Fact]
    public void EncodedSegments_AreDecodedBeforeMatching()
    {
        Assert.True(new PageRoutes(["/hello world"]).IsKnown("/hello%20world"));
    }
}
