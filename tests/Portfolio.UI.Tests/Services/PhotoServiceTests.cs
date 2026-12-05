using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Portfolio.UI.Models;
using Portfolio.UI.Services;
using Portfolio.UI.Services.Photos;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Services;

public class PhotoServiceTests
{
    private readonly InMemoryPhotoStore _store = new();
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 5, 20, 0, 0, TimeSpan.Zero));

    private PhotoService Service() => new(_store, NullLogger<PhotoService>.Instance, _time);

    private static PhotoModel Photo(string id, bool published = true) =>
        new() { Id = id, File = $"https://x.test/{id}.jpg", Title = id, Published = published };

    [Fact]
    public async Task NoCatalogYet_GivesAnEmptyGallery()
    {
        Assert.Equal(0, (await Service().GetGalleryAsync()).Count);
    }

    [Fact]
    public async Task ShowsOnlyPublishedPhotos()
    {
        _store.Seed(Photo("a"), Photo("draft", published: false), Photo("b"));

        var gallery = await Service().GetGalleryAsync();

        Assert.Equal(["a", "b"], gallery.Photos.Select(p => p.Id));
    }

    [Fact]
    public async Task CachesTheGallery_ForFiveMinutes()
    {
        _store.Seed(Photo("a"));
        var service = Service();

        var first = await service.GetGalleryAsync();
        _store.Seed(Photo("a"), Photo("b"));
        _time.Advance(PhotoService.CacheDuration - TimeSpan.FromSeconds(1));

        Assert.Same(first, await service.GetGalleryAsync());
        Assert.Equal(1, _store.CatalogLoads);

        _time.Advance(TimeSpan.FromSeconds(1));

        Assert.Equal(2, (await service.GetGalleryAsync()).Count);
        Assert.Equal(2, _store.CatalogLoads);
    }

    [Fact]
    public async Task Invalidate_ShowsChangesAtOnce()
    {
        _store.Seed(Photo("a"));
        var service = Service();
        await service.GetGalleryAsync();

        _store.Seed(Photo("a"), Photo("b"));
        service.Invalidate();

        Assert.Equal(2, (await service.GetGalleryAsync()).Count);
    }

    [Fact]
    public async Task ConcurrentRequests_ShareOneRead()
    {
        _store.Seed(Photo("a"));
        var service = Service();

        var galleries = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(service.GetGalleryAsync)));

        Assert.All(galleries, g => Assert.Same(galleries[0], g));
        Assert.Equal(1, _store.CatalogLoads);
    }

    [Fact]
    public async Task StorageFailure_GivesAnEmptyGallery_AndRetriesAfterThirtySeconds()
    {
        _store.LoadFailure = new IOException("storage is down");
        var service = Service();

        Assert.Equal(0, (await service.GetGalleryAsync()).Count);

        _store.LoadFailure = null;
        _store.Seed(Photo("a"));
        _time.Advance(PhotoService.RetryAfterFailure - TimeSpan.FromSeconds(1));
        Assert.Equal(0, (await service.GetGalleryAsync()).Count);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(1, (await service.GetGalleryAsync()).Count);
    }
}

public class PhotoCatalogJsonTests
{
    [Fact]
    public void RoundTrips_WithoutTheComputedUrls()
    {
        var photo = new PhotoModel
        {
            Id = "abc",
            File = "https://x.test/photos/abc.jpg",
            Thumbnail = "https://x.test/thumbs/abc.jpg",
            Title = "Lake",
            Location = "West Hartford, CT",
            DateTaken = new DateOnly(2026, 9, 5),
            Tags = ["Lake", "Connecticut"],
            Published = false,
            Uploaded = new DateTimeOffset(2026, 12, 5, 20, 0, 0, TimeSpan.Zero),
        };

        var json = JsonSerializer.Serialize(new[] { photo }, BlobPhotoStore.JsonOptions);
        var read = JsonSerializer.Deserialize<List<PhotoModel>>(json, BlobPhotoStore.JsonOptions)!.Single();

        Assert.Equal(photo with { Tags = read.Tags }, read);
        Assert.Equal(photo.Tags, read.Tags);
        Assert.DoesNotContain("imageUrl", json);
        Assert.DoesNotContain("thumbnailUrl", json);
        Assert.DoesNotContain("altText", json);
    }

    [Fact]
    public void Published_DefaultsToTrue_WhenMissing()
    {
        var read = JsonSerializer.Deserialize<List<PhotoModel>>("""[{ "id": "a", "file": "https://x.test/a.jpg" }]""", BlobPhotoStore.JsonOptions)!;

        Assert.True(read.Single().Published);
    }
}
