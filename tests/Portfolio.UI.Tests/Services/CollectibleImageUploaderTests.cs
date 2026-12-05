using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Logging.Abstractions;
using Portfolio.UI.Services;
using Portfolio.UI.Services.Images;

namespace Portfolio.UI.Tests.Services;

public class CollectibleImageUploaderTests
{
    private const string Url = "https://store.example/collectible-images/coins/7/abc.jpg";

    private readonly ICollectibleImageStore _store = Substitute.For<ICollectibleImageStore>();
    private readonly IPortfolioService _portfolio = Substitute.For<IPortfolioService>();
    private readonly CollectibleImageUploader _uploader;

    public CollectibleImageUploaderTests()
    {
        _uploader = new CollectibleImageUploader(_store, _portfolio, NullLogger<CollectibleImageUploader>.Instance);
        _store.SaveAsync(Arg.Any<int>(), Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Url);
        _portfolio.AddCollectibleImageAsync(Arg.Any<int>(), Arg.Any<string>()).Returns(true);
    }

    private static IBrowserFile File(byte[] content, string contentType = "image/jpeg", string name = "front.jpg", long? size = null)
    {
        var file = Substitute.For<IBrowserFile>();
        file.Name.Returns(name);
        file.ContentType.Returns(contentType);
        file.Size.Returns(size ?? content.Length);
        file.OpenReadStream(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns(_ => new MemoryStream(content));
        return file;
    }

    [Fact]
    public async Task StoresThePhoto_ThenLinksItToTheCollectible()
    {
        byte[]? stored = null;
        _store.SaveAsync(7, Arg.Do<Stream>(s => stored = ((MemoryStream)s).ToArray()), "image/jpeg", Arg.Any<CancellationToken>()).Returns(Url);

        var result = await _uploader.UploadAsync(7, File(CollectibleImageRulesTests.Jpeg));

        Assert.True(result.Succeeded);
        Assert.Equal(Url, result.Url);
        Assert.Equal(CollectibleImageRulesTests.Jpeg, stored);
        await _portfolio.Received(1).AddCollectibleImageAsync(7, Url);
    }

    [Fact]
    public async Task ReadsAtMostTheSizeLimit()
    {
        var file = File(CollectibleImageRulesTests.Jpeg);

        await _uploader.UploadAsync(7, file);

        file.Received(1).OpenReadStream(CollectibleImageRules.MaxBytes, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RejectedTypes_AreNeverStored()
    {
        var result = await _uploader.UploadAsync(7, File(CollectibleImageRulesTests.Jpeg, contentType: "image/gif", name: "a.gif"));

        Assert.Equal(new ImageUploadResult("a.gif", null, "Only JPEG, PNG and WebP photos can be uploaded."), result);
        await _store.DidNotReceiveWithAnyArgs().SaveAsync(default, default!, default!, default);
    }

    [Fact]
    public async Task FilesWhoseContentsDontMatchTheirType_AreNeverStored()
    {
        var result = await _uploader.UploadAsync(7, File("<html>not a photo</html>"u8.ToArray()));

        Assert.Equal("The file's contents don't match its type.", result.Error);
        await _store.DidNotReceiveWithAnyArgs().SaveAsync(default, default!, default!, default);
    }

    [Fact]
    public async Task UnreadableFiles_AreReported()
    {
        var file = File(CollectibleImageRulesTests.Jpeg);
        file.OpenReadStream(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns(_ => throw new IOException("too big"));

        var result = await _uploader.UploadAsync(7, file);

        Assert.Equal("The photo could not be read. It may be too large.", result.Error);
        await _store.DidNotReceiveWithAnyArgs().SaveAsync(default, default!, default!, default);
    }

    [Fact]
    public async Task StorageFailures_AreReported_AndNothingIsLinked()
    {
        _store.SaveAsync(Arg.Any<int>(), Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<string>(_ => throw new InvalidOperationException("storage down"));

        var result = await _uploader.UploadAsync(7, File(CollectibleImageRulesTests.Jpeg));

        Assert.Equal("The photo could not be saved to storage.", result.Error);
        await _portfolio.DidNotReceiveWithAnyArgs().AddCollectibleImageAsync(default, default!);
    }

    [Fact]
    public async Task WhenLinkingFails_TheStoredPhotoIsRemoved()
    {
        _portfolio.AddCollectibleImageAsync(7, Url).Returns(false);

        var result = await _uploader.UploadAsync(7, File(CollectibleImageRulesTests.Jpeg));

        Assert.Equal("The photo was stored but could not be linked to the collectible.", result.Error);
        await _store.Received(1).DeleteAsync(Url, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WhenCleanupAlsoFails_TheLinkErrorIsStillReported()
    {
        _portfolio.AddCollectibleImageAsync(7, Url).Returns(false);
        _store.DeleteAsync(Url, Arg.Any<CancellationToken>()).Returns(_ => throw new InvalidOperationException("storage down"));

        var result = await _uploader.UploadAsync(7, File(CollectibleImageRulesTests.Jpeg));

        Assert.Equal("The photo was stored but could not be linked to the collectible.", result.Error);
    }
}
