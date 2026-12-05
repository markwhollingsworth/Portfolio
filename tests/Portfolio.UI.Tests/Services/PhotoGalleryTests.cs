using Portfolio.UI.Models;
using Portfolio.UI.Services;

namespace Portfolio.UI.Tests.Services;

public class PhotoModelTests
{
    [Theory]
    [InlineData("sunset.jpg", "img/photography/sunset.jpg")]
    [InlineData("  sunset.jpg  ", "img/photography/sunset.jpg")]
    [InlineData("Grand Canyon #2.jpg", "img/photography/Grand%20Canyon%20%232.jpg")]
    [InlineData("arizona/route 66.jpg", "img/photography/arizona/route%2066.jpg")]
    [InlineData(@"arizona\thumbs\route.jpg", "img/photography/arizona/thumbs/route.jpg")]
    [InlineData("/images/elsewhere.jpg", "/images/elsewhere.jpg")]
    [InlineData("https://cdn.example.test/a b.jpg", "https://cdn.example.test/a b.jpg")]
    [InlineData("HTTP://cdn.example.test/a.jpg", "HTTP://cdn.example.test/a.jpg")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void ToUrl_PlacesRelativePathsInThePhotoFolder(string? path, string expected)
    {
        Assert.Equal(expected, PhotoModel.ToUrl(path));
    }

    [Fact]
    public void ThumbnailUrl_FallsBackToTheFullImage()
    {
        var photo = new PhotoModel { File = "a.jpg" };

        Assert.Equal("img/photography/a.jpg", photo.ImageUrl);
        Assert.Equal("img/photography/a.jpg", photo.ThumbnailUrl);
        Assert.Equal("img/photography/thumbs/a.jpg", (photo with { Thumbnail = "thumbs/a.jpg" }).ThumbnailUrl);
    }

    [Theory]
    [InlineData("Saguaro", "Saguaro")]
    [InlineData("", "Photograph")]
    [InlineData("  ", "Photograph")]
    public void AltText_IsTheTitle_OrAGenericLabel(string title, string expected)
    {
        Assert.Equal(expected, new PhotoModel { File = "a.jpg", Title = title }.AltText);
    }
}

public class PhotoGalleryTests
{
    private static PhotoModel Photo(string title, string? date = null, string? location = null, params string[] tags) => new()
    {
        File = title.ToLowerInvariant().Replace(' ', '-') + ".jpg",
        Title = title,
        Location = location,
        DateTaken = date == null ? null : DateOnly.Parse(date),
        Tags = tags,
    };

    private static readonly PhotoModel Saguaro = Photo("Saguaro at Dusk", "2023-05-01", "Tucson, AZ", "Arizona", "Desert", "Sunset");
    private static readonly PhotoModel Canyon = Photo("Canyon Rim", "2024-08-10", "Grand Canyon, AZ", "Arizona", "Landscape");
    private static readonly PhotoModel Harbor = Photo("Harbor Lights", "2022-12-24", "Mystic, CT", "Connecticut", "Night");
    private static readonly PhotoModel Barn = Photo("Red Barn", null, "Litchfield, CT", "Connecticut", "Landscape", "Sunset");

    private static PhotoGallery Gallery() => new([Saguaro, Canyon, Harbor, Barn]);

    private static string[] Titles(PhotoFilterResult result) => result.Photos.Select(p => p.Title).ToArray();

    [Fact]
    public void Photos_AreNewestFirst_WithUndatedLast()
    {
        Assert.Equal(["Canyon Rim", "Saguaro at Dusk", "Harbor Lights", "Red Barn"], Gallery().Photos.Select(p => p.Title));
    }

    [Fact]
    public void Photos_WithTheSameDate_KeepManifestOrder()
    {
        var gallery = new PhotoGallery([Photo("B", "2024-01-01"), Photo("A", "2024-01-01"), Photo("C")]);

        Assert.Equal(["B", "A", "C"], gallery.Photos.Select(p => p.Title));
    }

    [Fact]
    public void EntriesWithoutAFile_AreSkipped()
    {
        var gallery = new PhotoGallery([new PhotoModel { Title = "No file" }, new PhotoModel { File = "  " }, Saguaro]);

        Assert.Equal(1, gallery.Count);
    }

    [Fact]
    public void Empty_HasNoPhotos()
    {
        Assert.Equal(0, PhotoGallery.Empty.Count);
        Assert.Empty(PhotoGallery.Empty.Filter(["Arizona"], "x").Photos);
    }

    [Fact]
    public void Tags_AreTrimmed_Deduplicated_AndUseTheFirstSpelling()
    {
        var gallery = new PhotoGallery([
            new PhotoModel { File = "1.jpg", Tags = [" Sunset ", "sunset", "", "  ", "Desert"] },
            new PhotoModel { File = "2.jpg", Tags = ["SUNSET"] },
        ]);

        Assert.Equal(["Sunset", "Desert"], gallery.Photos[0].Tags);
        Assert.Equal(["Sunset"], gallery.Photos[1].Tags);
        Assert.Contains(new TagCount("Sunset", 2, false), gallery.Filter(null, null).Tags);
    }

    [Fact]
    public void Filter_WithNothingSelected_ReturnsEverything_AndCountsEveryTag()
    {
        var result = Gallery().Filter(null, null);

        Assert.Equal(4, result.Photos.Count);
        Assert.Equal(
            [
                new TagCount("Arizona", 2, false),
                new TagCount("Connecticut", 2, false),
                new TagCount("Landscape", 2, false),
                new TagCount("Sunset", 2, false),
                new TagCount("Desert", 1, false),
                new TagCount("Night", 1, false),
            ],
            result.Tags);
    }

    [Fact]
    public void Filter_ByOneTag_ReturnsPhotosWithThatTag_IgnoringCase()
    {
        Assert.Equal(["Saguaro at Dusk", "Red Barn"], Titles(Gallery().Filter(["sunset"], null)));
    }

    [Fact]
    public void Filter_BySeveralTags_ReturnsPhotosWithAllOfThem()
    {
        Assert.Equal(["Red Barn"], Titles(Gallery().Filter(["Connecticut", "Landscape"], null)));
    }

    [Fact]
    public void Filter_ListsSelectedTagsFirst_ThenTheTagsThatNarrowFurther()
    {
        var result = Gallery().Filter(["arizona"], null);

        Assert.Equal(
            [
                new TagCount("Arizona", 2, true),
                new TagCount("Desert", 1, false),
                new TagCount("Landscape", 1, false),
                new TagCount("Sunset", 1, false),
            ],
            result.Tags);
    }

    [Fact]
    public void Filter_KeepsUnknownTagsSelected_SoTheyCanBeRemoved()
    {
        var result = Gallery().Filter(["Iceland", " ", "iceland"], null);

        Assert.Empty(result.Photos);
        Assert.Equal([new TagCount("Iceland", 0, true)], result.Tags);
    }

    [Theory]
    [InlineData("barn", new[] { "Red Barn" })]
    [InlineData("MYSTIC", new[] { "Harbor Lights" })]
    [InlineData("night", new[] { "Harbor Lights" })]
    [InlineData("  az   canyon ", new[] { "Canyon Rim" })]
    [InlineData("ct sunset", new[] { "Red Barn" })]
    [InlineData("volcano", new string[0])]
    [InlineData("   ", new[] { "Canyon Rim", "Saguaro at Dusk", "Harbor Lights", "Red Barn" })]
    public void Filter_BySearch_MatchesEveryWord_AcrossTitleLocationAndTags(string search, string[] expected)
    {
        Assert.Equal(expected, Titles(Gallery().Filter(null, search)));
    }

    [Fact]
    public void Filter_BySearch_MatchesTheDescription()
    {
        var gallery = new PhotoGallery([new PhotoModel { File = "a.jpg", Title = "A", Description = "Taken from the old bridge" }]);

        Assert.Single(gallery.Filter(null, "bridge").Photos);
    }

    [Fact]
    public void Filter_CombinesTagsAndSearch()
    {
        Assert.Equal(["Saguaro at Dusk"], Titles(Gallery().Filter(["Sunset"], "tucson")));
    }

    [Fact]
    public void Filter_HandlesThousandsOfPhotos_Quickly()
    {
        var photos = Enumerable.Range(0, 5000)
            .Select(i => Photo($"Photo {i}", $"2020-01-{i % 28 + 1:00}", $"Place {i % 50}", $"Tag{i % 40}", $"Group{i % 7}", "All"))
            .ToList();
        var gallery = new PhotoGallery(photos);

        gallery.Filter(["All"], "place"); // warm up

        var timer = System.Diagnostics.Stopwatch.StartNew();
        for (var i = 0; i < 100; i++)
        {
            gallery.Filter(["All", "Group3"], "place 1");
        }

        timer.Stop();

        // Generous so a busy CI agent does not flake: one filter is well under a millisecond on a laptop.
        Assert.True(timer.ElapsedMilliseconds < 2000, $"100 filters of 5,000 photos took {timer.ElapsedMilliseconds} ms.");
    }
}
