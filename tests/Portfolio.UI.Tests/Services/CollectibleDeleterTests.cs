using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute.ExceptionExtensions;
using Portfolio.UI.Services;
using Portfolio.UI.Services.Images;

namespace Portfolio.UI.Tests.Services;

public class CollectibleDeleterTests
{
    private const string Front = "https://store.example/collectible-images/coins/7/front.jpg";
    private const string Back = "https://store.example/collectible-images/coins/7/back.jpg";

    private readonly ICollectibleImageStore _store = Substitute.For<ICollectibleImageStore>();
    private readonly IPortfolioService _portfolio = Substitute.For<IPortfolioService>();
    private readonly CollectibleDeleter _deleter;

    public CollectibleDeleterTests()
    {
        _deleter = new CollectibleDeleter(_store, _portfolio, NullLogger<CollectibleDeleter>.Instance);
        _portfolio.GetCollectibleImagesAsync(7).Returns(new List<string> { Front, Back });
        _portfolio.DeleteCollectibleAsync(7).Returns(true);
    }

    [Fact]
    public async Task DeletesTheCollectible_ThenItsPhotos()
    {
        Assert.True(await _deleter.DeleteAsync(7));

        Received.InOrder(() =>
        {
            _portfolio.GetCollectibleImagesAsync(7);
            _portfolio.DeleteCollectibleAsync(7);
            _store.DeleteAsync(Front, Arg.Any<CancellationToken>());
            _store.DeleteAsync(Back, Arg.Any<CancellationToken>());
        });
    }

    [Fact]
    public async Task KeepsThePhotos_WhenTheCollectibleWasNotDeleted()
    {
        _portfolio.DeleteCollectibleAsync(7).Returns(false);

        Assert.False(await _deleter.DeleteAsync(7));

        await _store.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StillSucceeds_WhenAPhotoCannotBeRemoved()
    {
        _store.DeleteAsync(Front, Arg.Any<CancellationToken>()).ThrowsAsync(new InvalidOperationException("storage down"));

        Assert.True(await _deleter.DeleteAsync(7));

        await _store.Received(1).DeleteAsync(Back, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeletesACollectibleWithoutPhotos()
    {
        _portfolio.GetCollectibleImagesAsync(8).Returns(new List<string>());
        _portfolio.DeleteCollectibleAsync(8).Returns(true);

        Assert.True(await _deleter.DeleteAsync(8));

        await _store.DidNotReceive().DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task IgnoresInvalidIds(int id)
    {
        Assert.False(await _deleter.DeleteAsync(id));

        await _portfolio.DidNotReceive().DeleteCollectibleAsync(Arg.Any<int>());
    }
}
