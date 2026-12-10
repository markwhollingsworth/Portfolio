using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Shared.Models;
using Portfolio.UI.Models;
using Portfolio.UI.Pages;
using Portfolio.UI.Services;
using Portfolio.UI.Tests.TestHelpers;
using IndexPage = Portfolio.UI.Pages.Index;

namespace Portfolio.UI.Tests.Pages;

public class PhotographyTests : UiTestContext
{
    private static PhotoModel Photo(string title, string date, string? location, params string[] tags) => new()
    {
        File = title.ToLowerInvariant().Replace(' ', '-') + ".jpg",
        Title = title,
        Location = location,
        DateTaken = DateOnly.Parse(date),
        Description = $"About {title}",
        Tags = tags,
    };

    private static readonly PhotoModel[] Sample =
    [
        Photo("Canyon Rim", "2024-08-10", "Grand Canyon, AZ", "Arizona", "Landscape"),
        Photo("Saguaro at Dusk", "2023-05-01", "Tucson, AZ", "Arizona", "Sunset"),
        Photo("Harbor Lights", "2022-12-24", "Mystic, CT", "Connecticut", "Night"),
    ];

    private void HasPhotos(params PhotoModel[] photos) => Photos.GetGalleryAsync().Returns(new PhotoGallery(photos));

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<Photography> RenderPage(params string[] tags)
    {
        // Query parameters reach the page through the URL, as they do in the browser.
        Navigation.NavigateTo(TagUrl(tags));
        return Render<Photography>();
    }

    private string TagUrl(string[] tags) =>
        Navigation.GetUriWithQueryParameters("/photography", new Dictionary<string, object?> { ["tag"] = tags.Length == 0 ? null : tags });

    private static string[] Titles(IRenderedComponent<Photography> cut) =>
        cut.FindAll(".photo-title").Select(e => e.TextContent).ToArray();

    [Fact]
    public void ShowsLoadingIndicator_UntilTheGalleryLoads()
    {
        var pending = new TaskCompletionSource<PhotoGallery>();
        Photos.GetGalleryAsync().Returns(pending.Task);

        var cut = RenderPage();

        Assert.Equal("Loading photographs…", cut.FindComponent<LoadingIndicator>().Instance.Text);

        pending.SetResult(new PhotoGallery(Sample));

        cut.WaitForAssertion(() => Assert.Equal(3, cut.FindAll(".photo-tile").Count));
    }

    [Fact]
    public void EmptyGallery_SaysPhotosAreComing()
    {
        var cut = RenderPage();

        Assert.NotNull(cut.Find(".photo-empty"));
        Assert.Empty(cut.FindAll(".photo-grid"));
    }

    [Fact]
    public void RendersEachPhoto_NewestFirst_WithThumbnailTitleAndLocation()
    {
        HasPhotos(Sample);

        var cut = RenderPage();

        Assert.Equal(["Canyon Rim", "Saguaro at Dusk", "Harbor Lights"], Titles(cut));
        Assert.Equal(["Grand Canyon, AZ", "Tucson, AZ", "Mystic, CT"], cut.FindAll(".photo-meta").Select(e => e.TextContent));
        var img = cut.Find(".photo-tile img");
        Assert.Equal("img/photography/canyon-rim.jpg", img.GetAttribute("src"));
        Assert.Equal("Canyon Rim", img.GetAttribute("alt"));
        Assert.Equal("async", img.GetAttribute("decoding"));
        Assert.Equal("3 photographs", cut.Find(".photo-result-count").TextContent);
    }

    [Fact]
    public void LoadsTheFirstRowEagerly_AndTheRestLazily()
    {
        HasPhotos(Enumerable.Range(1, 10).Select(i => Photo($"P{i}", $"2024-01-{i:00}", null)).ToArray());

        var loading = RenderPage().FindAll(".photo-tile img").Select(i => i.GetAttribute("loading")).ToList();

        Assert.All(loading.Take(Photography.EagerImageCount), l => Assert.Equal("eager", l));
        Assert.All(loading.Skip(Photography.EagerImageCount), l => Assert.Equal("lazy", l));
    }

    [Fact]
    public void RendersOnePageAtATime_AndShowMoreAddsTheNext()
    {
        var total = Photography.PageSize * 2 + 5;
        HasPhotos(Enumerable.Range(1, total).Select(i => Photo($"P{i}", "2024-01-01", null)).ToArray());

        var cut = RenderPage();
        Assert.Equal(Photography.PageSize, cut.FindAll(".photo-tile").Count);
        Assert.Contains($"{total - Photography.PageSize} remaining", cut.Find(".photo-show-more").TextContent);

        cut.Find(".photo-show-more").Click();
        Assert.Equal(Photography.PageSize * 2, cut.FindAll(".photo-tile").Count);

        cut.Find(".photo-show-more").Click();
        Assert.Equal(total, cut.FindAll(".photo-tile").Count);
        Assert.Empty(cut.FindAll(".photo-show-more"));
    }

    [Fact]
    public void ShowsTagChips_WithCounts()
    {
        HasPhotos(Sample);

        var chips = RenderPage().FindAll(".photo-tags .photo-tag");

        Assert.Equal("Arizona 2", chips[0].TextContent.Trim());
        Assert.All(chips, c => Assert.Equal("false", c.GetAttribute("aria-pressed")));
    }

    [Fact]
    public void TagsFromTheQuery_FilterThePhotos_AndShowAsSelected()
    {
        HasPhotos(Sample);

        var cut = RenderPage("arizona", "sunset");

        Assert.Equal(["Saguaro at Dusk"], Titles(cut));
        var selected = cut.FindAll(".photo-tag.active").Select(c => c.TextContent.Trim()).ToArray();
        Assert.Equal(["Arizona 1", "Sunset 1"], selected);
        Assert.Equal("1 photograph", cut.Find(".photo-result-count").TextContent);
    }

    [Fact]
    public void ClickingATag_AddsItToTheUrl()
    {
        HasPhotos(Sample);
        var cut = RenderPage("Arizona");

        cut.FindAll(".photo-tag").Single(c => c.TextContent.Trim().StartsWith("Sunset")).Click();

        Assert.EndsWith("/photography?tag=Arizona&tag=Sunset", Navigation.Uri);
    }

    [Fact]
    public void ClickingASelectedTag_RemovesItFromTheUrl()
    {
        HasPhotos(Sample);
        var cut = RenderPage("Arizona");

        cut.Find(".photo-tag.active").Click();

        Assert.EndsWith("/photography", Navigation.Uri);
    }

    [Fact]
    public void Search_FiltersAsYouType()
    {
        HasPhotos(Sample);
        var cut = RenderPage();

        cut.Find("input[type=search]").Input("mystic");

        Assert.Equal(["Harbor Lights"], Titles(cut));
    }

    [Fact]
    public void NoMatches_ShowsAMessage_AndClearFiltersResetsTheSearch()
    {
        HasPhotos(Sample);
        var cut = RenderPage();

        cut.Find("input[type=search]").Input("volcano");
        Assert.NotNull(cut.Find(".photo-no-results"));

        cut.Find(".photo-clear").Click();

        Assert.Equal(3, cut.FindAll(".photo-tile").Count);
        Assert.Equal("", cut.Find("input[type=search]").GetAttribute("value"));
    }

    [Fact]
    public void ClearFilters_RemovesTagsFromTheUrl()
    {
        HasPhotos(Sample);
        var cut = RenderPage("Night");

        cut.Find(".photo-clear").Click();

        Assert.EndsWith("/photography", Navigation.Uri);
    }

    [Fact]
    public void ClearFilters_IsHidden_WithoutFilters()
    {
        HasPhotos(Sample);

        Assert.Empty(RenderPage().FindAll(".photo-clear"));
    }

    [Fact]
    public void ClickingAPhoto_OpensTheFullImageWithItsDetails()
    {
        HasPhotos(Sample);
        var cut = RenderPage();

        cut.FindAll(".photo-tile-button")[1].Click();

        var lightbox = cut.Find(".photo-lightbox");
        Assert.Equal("img/photography/saguaro-at-dusk.jpg", lightbox.QuerySelector(".photo-lightbox-body img")!.GetAttribute("src"));
        Assert.Equal("Saguaro at Dusk", lightbox.QuerySelector("h3")!.TextContent);
        Assert.Equal("Tucson, AZ · May 2023", lightbox.QuerySelector(".photo-lightbox-meta")!.TextContent);
        Assert.Equal("About Saguaro at Dusk", lightbox.QuerySelector(".photo-lightbox-description")!.TextContent);
        Assert.Equal("2 / 3", lightbox.QuerySelector(".photo-lightbox-counter")!.TextContent);
    }

    [Fact]
    public void Lightbox_PreloadsTheNeighbouringPhotos()
    {
        HasPhotos(Sample);
        var cut = RenderPage();

        cut.FindAll(".photo-tile-button")[0].Click();

        var preloaded = cut.FindAll(".photo-preload").Select(i => i.GetAttribute("src")).ToArray();
        Assert.Equal(["img/photography/saguaro-at-dusk.jpg", "img/photography/harbor-lights.jpg"], preloaded);
    }

    [Fact]
    public void Lightbox_NextAndPrevious_WrapAround()
    {
        HasPhotos(Sample);
        var cut = RenderPage();
        cut.FindAll(".photo-tile-button")[2].Click();

        cut.Find(".photo-lightbox-next").Click();
        Assert.Equal("Canyon Rim", cut.Find(".photo-lightbox h3").TextContent);

        cut.Find(".photo-lightbox-prev").Click();
        Assert.Equal("Harbor Lights", cut.Find(".photo-lightbox h3").TextContent);
    }

    [Theory]
    [InlineData("ArrowRight", "Harbor Lights")]
    [InlineData("ArrowLeft", "Canyon Rim")]
    [InlineData("Enter", "Saguaro at Dusk")]
    public void Lightbox_ArrowKeysMoveBetweenPhotos(string key, string expected)
    {
        HasPhotos(Sample);
        var cut = RenderPage();
        cut.FindAll(".photo-tile-button")[1].Click();

        cut.Find(".photo-lightbox").KeyDown(key);

        Assert.Equal(expected, cut.Find(".photo-lightbox h3").TextContent);
    }

    [Fact]
    public void Lightbox_ClosesWithEscape_TheCloseButton_OrTheBackdrop()
    {
        HasPhotos(Sample);
        var cut = RenderPage();

        cut.FindAll(".photo-tile-button")[0].Click();
        cut.Find(".photo-lightbox").KeyDown("Escape");
        Assert.Empty(cut.FindAll(".photo-lightbox"));

        cut.FindAll(".photo-tile-button")[0].Click();
        cut.Find(".photo-lightbox-close").Click();
        Assert.Empty(cut.FindAll(".photo-lightbox"));

        cut.FindAll(".photo-tile-button")[0].Click();
        cut.Find(".photo-lightbox").Click();
        Assert.Empty(cut.FindAll(".photo-lightbox"));
    }

    [Fact]
    public void Lightbox_IsFocused_SoTheKeyboardWorksAtOnce()
    {
        HasPhotos(Sample);
        var cut = RenderPage();

        cut.FindAll(".photo-tile-button")[0].Click();

        Assert.Single(JSInterop.Invocations, i => i.Identifier.Contains("focus", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Lightbox_WithOnePhoto_HasNoPreviousOrNext()
    {
        HasPhotos(Sample[0]);
        var cut = RenderPage();

        cut.Find(".photo-tile-button").Click();

        Assert.Empty(cut.FindAll(".photo-lightbox-nav"));
        Assert.Empty(cut.FindAll(".photo-preload"));
    }

    [Fact]
    public void Lightbox_TagShowsOnlyThatTag()
    {
        HasPhotos(Sample);
        var cut = RenderPage();
        cut.FindAll(".photo-tile-button")[2].Click();

        cut.FindAll(".photo-lightbox .photo-tag").Single(t => t.TextContent == "Night").Click();

        Assert.EndsWith("/photography?tag=Night", Navigation.Uri);
    }

    [Fact]
    public void ChangingTheTags_ClosesTheLightbox()
    {
        HasPhotos(Sample);
        var cut = RenderPage();
        cut.FindAll(".photo-tile-button")[0].Click();

        Navigation.NavigateTo(TagUrl(["Night"]));

        Assert.Empty(cut.FindAll(".photo-lightbox"));
        Assert.Equal(["Harbor Lights"], Titles(cut));
    }
}

public class IndexTests : UiTestContext
{
    [Fact]
    public void HasAFullWidthPhotographySection_LinkingToThePhotographyPage()
    {
        var cut = Render<IndexPage>();

        var section = cut.Find(".home-photography");
        Assert.Equal("col-12", section.ParentElement!.ClassName);
        Assert.Equal("Photography", section.QuerySelector(".card-title")!.TextContent);
        Assert.Contains(section.QuerySelectorAll("a"), a => a.GetAttribute("href") == "/photography" && a.TextContent == "View photographs");
    }

    [Fact]
    public void WithNoPhotos_ShowsNoPreviewStrip()
    {
        Assert.Empty(Render<IndexPage>().FindAll(".home-photo-strip"));
    }

    [Fact]
    public void PreviewsTheMostRecentPhotos_AsLazyThumbnails()
    {
        var photos = Enumerable.Range(1, 6)
            .Select(i => new PhotoModel { File = $"p{i}.jpg", Thumbnail = $"thumbs/p{i}.jpg", Title = $"P{i}", DateTaken = new DateOnly(2024, 1, i) })
            .ToArray();
        Photos.GetGalleryAsync().Returns(new PhotoGallery(photos));

        var images = Render<IndexPage>().FindAll(".home-photo-strip img");

        Assert.Equal(IndexPage.FeaturedCount, images.Count);
        Assert.Equal(["P6", "P5", "P4", "P3"], images.Select(i => i.GetAttribute("alt")));
        Assert.Equal("img/photography/thumbs/p6.jpg", images[0].GetAttribute("src"));
        Assert.All(images, i => Assert.Equal("lazy", i.GetAttribute("loading")));
    }
}

public class HomeHeroTests : UiTestContext
{
    [Fact]
    public void Hero_UsesTheNewestPhotograph_AsItsBackground()
    {
        Photos.GetGalleryAsync().Returns(new PhotoGallery(
        [
            new PhotoModel { File = "old.jpg", Title = "Old", DateTaken = new DateOnly(2020, 1, 1) },
            new PhotoModel { File = "new.jpg", Title = "New", DateTaken = new DateOnly(2024, 1, 1) },
        ]));

        var style = Render<IndexPage>().Find(".home-hero").GetAttribute("style");

        Assert.Equal("background-image: url('img/photography/new.jpg');", style);
    }

    [Fact]
    public void Hero_FallsBackToTheGradient_WithoutPhotographs()
    {
        Assert.Null(Render<IndexPage>().Find(".home-hero").GetAttribute("style"));
    }

    private static string[][] Stats(IRenderedComponent<IndexPage> cut) =>
        cut.FindAll("#homeStats .home-hero-stat")
            .Select(s => new[] { s.QuerySelector("dd")!.TextContent, s.QuerySelector("dt")!.TextContent })
            .ToArray();

    [Fact]
    public void Hero_ShowsTheCollectionAtAGlance_InsteadOfButtons()
    {
        Photos.GetGalleryAsync().Returns(new PhotoGallery(
        [
            new PhotoModel { File = "a.jpg", Title = "A", DateTaken = new DateOnly(2020, 1, 1) },
            new PhotoModel { File = "b.jpg", Title = "B", DateTaken = new DateOnly(2021, 1, 1) },
        ]));
        Portfolio.GetMapsAsync().Returns(
        [
            new MapModel { Id = 1, Year = "1956", State = "AZ" },
            new MapModel { Id = 2, Year = "1930", State = "AZ", ImageUrl = "https://maps.test/2.jpg" },
            new MapModel { Id = 3, Year = "1993", State = "AZ" },
            new MapModel { Id = 4, Year = "n.d.", State = "AZ" },
        ]);

        var cut = Render<IndexPage>();

        Assert.Equal(
        [
            ["4", "Historic road maps"],
            ["1930–1993", "Years the maps cover"],
            ["2", "Photographs"],
            ["1999", "Collecting coins since"],
        ], Stats(cut));
        Assert.Empty(cut.FindAll(".home-hero a"));
    }

    [Fact]
    public void Hero_LeavesOutCountsItCouldNotLoad()
    {
        Portfolio.GetMapsAsync().Returns((IEnumerable<MapModel>?)null);

        Assert.Equal([["1999", "Collecting coins since"]], Stats(Render<IndexPage>()));
    }
}
