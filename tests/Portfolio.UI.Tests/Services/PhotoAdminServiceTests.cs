using Microsoft.Extensions.Logging.Abstractions;
using Portfolio.UI.Models;
using Portfolio.UI.Services;
using Portfolio.UI.Services.Photos;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Services;

public class PhotoAdminServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 20, 0, 0, TimeSpan.Zero);

    private readonly InMemoryPhotoStore _store = new();
    private readonly IPhotoService _gallery = Substitute.For<IPhotoService>();
    private readonly ManualTimeProvider _time = new(Now);

    private PhotoAdminService Service() => new(_store, _gallery, NullLogger<PhotoAdminService>.Instance, _time);

    private static PhotoModel Photo(string id, DateTimeOffset? uploaded = null) => new()
    {
        Id = id,
        File = $"{InMemoryPhotoStore.BaseUrl}photos/{id}.jpg",
        Thumbnail = $"{InMemoryPhotoStore.BaseUrl}thumbs/{id}.jpg",
        Title = $"Photo {id}",
        Uploaded = uploaded,
    };

    private static PhotoDetails Details(string title = "Lake", bool published = true, params string[] tags) =>
        new(title, "West Hartford, CT", new DateOnly(2026, 9, 5), tags, "Morning", published);

    private Task<PhotoUploadResult> Upload(byte[] bytes, string contentType = "image/jpeg", string name = "IMG_1.jpeg") =>
        Service().AddAsync(name, contentType, bytes.Length, new MemoryStream(bytes));

    [Fact]
    public async Task GetAll_ListsEveryPhoto_IncludingDrafts_NewestUploadFirst()
    {
        _store.Seed(Photo("old", Now.AddDays(-2)), Photo("new", Now) with { Published = false }, Photo("mid", Now.AddDays(-1)));

        var photos = await Service().GetAllAsync();

        Assert.Equal(["new", "mid", "old"], photos.Select(p => p.Id));
    }

    [Fact]
    public async Task Get_FindsOnePhoto_DraftsIncluded_OrNull()
    {
        _store.Seed(Photo("a"), Photo("draft") with { Published = false });

        Assert.Equal("draft", (await Service().GetAsync("draft"))?.Id);
        Assert.Equal("a", (await Service().GetAsync("a"))?.Id);
        Assert.Null(await Service().GetAsync("missing"));
    }

    [Fact]
    public async Task Add_StoresBothImages_AndAddsAnUnpublishedDraft()
    {
        var result = await Upload(TestImages.Jpeg(4032, 3024, dateTaken: "2026:08:22 21:14:51"));

        Assert.True(result.Succeeded);
        var photo = Assert.Single(_store.Photos);
        Assert.Equal(result.Photo, photo);
        Assert.Matches("^[0-9a-f]{32}$", photo.Id);
        Assert.Equal($"{InMemoryPhotoStore.BaseUrl}photos/{photo.Id}.jpg", photo.File);
        Assert.Equal($"{InMemoryPhotoStore.BaseUrl}thumbs/{photo.Id}.jpg", photo.Thumbnail);
        Assert.False(photo.Published);
        Assert.Equal(new DateOnly(2026, 8, 22), photo.DateTaken);
        Assert.Equal(Now, photo.Uploaded);
        Assert.Equal(string.Empty, photo.Title);
        Assert.Equal(2, _store.Images.Count);
        _gallery.Received(1).Invalidate();
    }

    [Fact]
    public async Task Add_StoresTheProcessedImage_NotTheOriginal()
    {
        var original = TestImages.Jpeg(4032, 3024);

        var result = await Upload(original);

        var stored = _store.Images[result.Photo!.File];
        Assert.NotEqual(original, stored);
        using var codec = SkiaSharp.SKCodec.Create(new SkiaSharp.SKMemoryStream(stored));
        Assert.Equal(2400, codec.Info.Width);
    }

    [Fact]
    public async Task Add_KeepsPhotosOthersAddedMeanwhile()
    {
        _store.Seed(Photo("existing"));
        _store.SomeoneElseSavesFirst(photos => [.. photos, Photo("theirs")]);

        var result = await Upload(TestImages.Jpeg());

        Assert.True(result.Succeeded);
        Assert.Equal(["existing", "theirs", result.Photo!.Id], _store.Photos.Select(p => p.Id));
    }

    [Theory]
    [InlineData("image/gif", "Only JPEG, PNG and WebP photos can be uploaded.")]
    [InlineData("application/pdf", "Only JPEG, PNG and WebP photos can be uploaded.")]
    public async Task Add_RefusesOtherFileTypes(string contentType, string error)
    {
        var result = await Upload(TestImages.Jpeg(), contentType);

        Assert.Equal(error, result.Error);
        Assert.Empty(_store.Images);
        Assert.Empty(_store.Photos);
    }

    [Fact]
    public async Task Add_RefusesFilesWhoseContentsDontMatchTheirType()
    {
        var result = await Upload(TestImages.Png(), "image/jpeg");

        Assert.Equal("The file's contents don't match its type.", result.Error);
        Assert.Empty(_store.Images);
    }

    [Fact]
    public async Task Add_RefusesUnreadableImages()
    {
        var result = await Upload(TestImages.BrokenJpeg());

        Assert.Equal("The file isn't a photo that can be read.", result.Error);
        Assert.Empty(_store.Images);
    }

    [Fact]
    public async Task Add_RefusesEmptyAndOversizedFiles()
    {
        Assert.Equal("The file is empty.", (await Service().AddAsync("a.jpg", "image/jpeg", 0, new MemoryStream())).Error);
        Assert.Contains("larger than", (await Service().AddAsync("a.jpg", "image/jpeg", 11 * 1024 * 1024, new MemoryStream())).Error);
    }

    [Fact]
    public async Task Add_RemovesTheFullImage_WhenTheThumbnailCantBeSaved()
    {
        _store.FailImage = name => name.StartsWith("thumbs/");

        var result = await Upload(TestImages.Jpeg());

        Assert.Equal("The photo could not be saved to storage.", result.Error);
        Assert.Empty(_store.Images);
        Assert.Single(_store.DeletedImages);
        Assert.Empty(_store.Photos);
    }

    [Fact]
    public async Task Add_RemovesBothImages_WhenTheCatalogCantBeSaved()
    {
        _store.SaveFailure = new IOException("storage is down");

        var result = await Upload(TestImages.Jpeg());

        Assert.Equal("The photo could not be saved to storage.", result.Error);
        Assert.Empty(_store.Images);
        Assert.Equal(2, _store.DeletedImages.Count);
        _gallery.DidNotReceive().Invalidate();
    }

    [Fact]
    public async Task Update_ChangesTheDetails_AndRefreshesTheGallery()
    {
        _store.Seed(Photo("a"), Photo("b"));

        var updated = await Service().UpdateAsync("b", new("  Still water ", "  West Hartford, CT ", new DateOnly(2026, 9, 5), [" Lake ", "lake", "", "Connecticut"], "  ", true));

        Assert.NotNull(updated);
        var saved = _store.Photos[1];
        Assert.Equal(updated, saved);
        Assert.Equal("Still water", saved.Title);
        Assert.Equal("West Hartford, CT", saved.Location);
        Assert.Equal(new DateOnly(2026, 9, 5), saved.DateTaken);
        Assert.Equal(["Lake", "Connecticut"], saved.Tags);
        Assert.Null(saved.Description);
        Assert.True(saved.Published);
        Assert.Equal(Photo("b").File, saved.File);
        Assert.Equal("Photo a", _store.Photos[0].Title);
        _gallery.Received(1).Invalidate();
    }

    [Fact]
    public async Task Update_OfAMissingPhoto_ReturnsNull_AndSavesNothing()
    {
        _store.Seed(Photo("a"));

        Assert.Null(await Service().UpdateAsync("gone", Details()));
        Assert.Equal(0, _store.CatalogSaves);
        _gallery.DidNotReceive().Invalidate();
    }

    [Fact]
    public async Task Update_RetriesWhenSomeoneElseSavedFirst_KeepingTheirChange()
    {
        _store.Seed(Photo("a"), Photo("b"));
        _store.SomeoneElseSavesFirst(photos => [.. photos.Select(p => p.Id == "b" ? p with { Title = "Their title" } : p)]);

        await Service().UpdateAsync("a", Details("My title"));

        Assert.Equal("My title", _store.Photos[0].Title);
        Assert.Equal("Their title", _store.Photos[1].Title);
    }

    [Fact]
    public async Task Update_GivesUp_AfterRepeatedConflicts()
    {
        _store.Seed(Photo("a"));
        var store = Substitute.For<IPhotoStore>();
        store.LoadCatalogAsync(default).ReturnsForAnyArgs(new PhotoCatalog([Photo("a")], "1"));
        store.SaveCatalogAsync(default!, default, default).ReturnsForAnyArgs<string>(_ => throw new PhotoCatalogConflictException());
        var service = new PhotoAdminService(store, _gallery, NullLogger<PhotoAdminService>.Instance, _time);

        await Assert.ThrowsAsync<PhotoCatalogConflictException>(() => service.UpdateAsync("a", Details()));
        await store.ReceivedWithAnyArgs(PhotoAdminService.MaxAttempts).SaveCatalogAsync(default!, default, default);
    }

    [Fact]
    public async Task Delete_RemovesTheEntryAndBothImages()
    {
        var a = Photo("a");
        _store.Seed(a, Photo("b"));

        Assert.True(await Service().DeleteAsync("a"));

        Assert.Equal(["b"], _store.Photos.Select(p => p.Id));
        Assert.Equal([a.File, a.Thumbnail!], _store.DeletedImages);
        _gallery.Received(1).Invalidate();
    }

    [Fact]
    public async Task Delete_OfAMissingPhoto_ReturnsFalse()
    {
        _store.Seed(Photo("a"));

        Assert.False(await Service().DeleteAsync("gone"));
        Assert.Empty(_store.DeletedImages);
        Assert.Equal(0, _store.CatalogSaves);
    }

    [Fact]
    public void CleanTags_TrimsAndDropsBlanksAndRepeats()
    {
        Assert.Equal(["Sunset", "Lake"], PhotoAdminService.CleanTags([" Sunset", "SUNSET", "", "  ", "Lake"]));
        Assert.Empty(PhotoAdminService.CleanTags(null));
    }
}
