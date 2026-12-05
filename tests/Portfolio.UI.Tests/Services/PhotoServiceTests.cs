using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using Portfolio.UI.Services;

namespace Portfolio.UI.Tests.Services;

public sealed class PhotoServiceTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("photo-service-tests").FullName;
    private readonly TestFileProvider _files;

    public PhotoServiceTests()
    {
        _files = new TestFileProvider(_root);
    }

    public void Dispose()
    {
        _files.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private PhotoService Service() => new(_files, NullLogger<PhotoService>.Instance);

    private void WriteManifest(string json)
    {
        Directory.CreateDirectory(Path.Combine(_root, "data"));
        File.WriteAllText(Path.Combine(_root, "data", "photos.json"), json);
    }

    private void WriteImage(string relativePath)
    {
        var path = Path.Combine(_root, "img", "photography", relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, [0xFF, 0xD8]);
    }

    [Fact]
    public async Task MissingManifest_GivesAnEmptyGallery()
    {
        Assert.Equal(0, (await Service().GetGalleryAsync()).Count);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[{ \"file\": \"a.jpg\", \"dateTaken\": \"June 2024\" }]")]
    [InlineData("{ \"file\": \"a.jpg\" }")]
    public async Task InvalidManifest_GivesAnEmptyGallery(string json)
    {
        WriteManifest(json);

        Assert.Equal(0, (await Service().GetGalleryAsync()).Count);
    }

    [Fact]
    public async Task ReadsTheManifest_WithCommentsAndTrailingCommas()
    {
        WriteManifest("""
            // My photos
            [
              {
                "file": "saguaro.jpg",
                "title": "Saguaro",
                "description": "At dusk",
                "location": "Tucson, AZ",
                "dateTaken": "2023-05-01",
                "tags": [ "Arizona", "Desert", ],
              },
            ]
            """);

        var photo = Assert.Single((await Service().GetGalleryAsync()).Photos);

        Assert.Equal("saguaro.jpg", photo.File);
        Assert.Equal("Saguaro", photo.Title);
        Assert.Equal("At dusk", photo.Description);
        Assert.Equal("Tucson, AZ", photo.Location);
        Assert.Equal(new DateOnly(2023, 5, 1), photo.DateTaken);
        Assert.Equal(["Arizona", "Desert"], photo.Tags);
    }

    [Fact]
    public async Task EmptyManifest_GivesAnEmptyGallery()
    {
        WriteManifest("[]");

        Assert.Equal(0, (await Service().GetGalleryAsync()).Count);
    }

    [Fact]
    public async Task UsesAThumbnailFromTheThumbsFolder_WhenOneExists()
    {
        WriteImage("saguaro.jpg");
        WriteImage("thumbs/saguaro.jpg");
        WriteImage("arizona/canyon.png");
        WriteImage("arizona/thumbs/canyon.jpg");
        WriteImage("barn.jpg");
        WriteManifest("""
            [
              { "file": "saguaro.jpg", "dateTaken": "2024-01-04" },
              { "file": "arizona/canyon.png", "dateTaken": "2024-01-03" },
              { "file": "barn.jpg", "dateTaken": "2024-01-02" },
              { "file": "harbor.jpg", "thumbnail": "small/harbor.jpg", "dateTaken": "2024-01-01" },
              { "file": "https://cdn.example.test/remote.jpg" }
            ]
            """);

        var photos = (await Service().GetGalleryAsync()).Photos;

        Assert.Equal("img/photography/thumbs/saguaro.jpg", photos[0].ThumbnailUrl);
        Assert.Equal("img/photography/arizona/thumbs/canyon.jpg", photos[1].ThumbnailUrl);
        Assert.Equal("img/photography/barn.jpg", photos[2].ThumbnailUrl);
        Assert.Equal("img/photography/small/harbor.jpg", photos[3].ThumbnailUrl);
        Assert.Equal("https://cdn.example.test/remote.jpg", photos[4].ThumbnailUrl);
    }

    [Fact]
    public async Task CachesTheGallery_AcrossCalls()
    {
        WriteManifest("""[{ "file": "a.jpg" }]""");
        var service = Service();

        var first = await service.GetGalleryAsync();
        WriteManifest("""[{ "file": "a.jpg" }, { "file": "b.jpg" }]""");
        var second = await service.GetGalleryAsync();

        Assert.Same(first, second);
        Assert.Equal(1, second.Count);
    }

    [Fact]
    public async Task ConcurrentCalls_ShareOneLoad()
    {
        WriteManifest("""[{ "file": "a.jpg" }]""");
        var service = Service();

        var galleries = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(service.GetGalleryAsync)));

        Assert.All(galleries, g => Assert.Same(galleries[0], g));
    }

    [Fact]
    public async Task ReloadsTheGallery_WhenTheManifestChanges()
    {
        WriteManifest("""[{ "file": "a.jpg" }]""");
        var service = Service();
        Assert.Equal(1, (await service.GetGalleryAsync()).Count);

        WriteManifest("""[{ "file": "a.jpg" }, { "file": "b.jpg" }]""");
        _files.SignalChange();

        Assert.Equal(2, (await service.GetGalleryAsync()).Count);
    }

    /// <summary>A physical file provider whose change notifications the test raises itself, so the test never waits on the OS.</summary>
    private sealed class TestFileProvider(string root) : IFileProvider, IDisposable
    {
        private readonly PhysicalFileProvider _inner = new(root);
        private CancellationTokenSource _change = new();

        public IFileInfo GetFileInfo(string subpath) => _inner.GetFileInfo(subpath);

        public IDirectoryContents GetDirectoryContents(string subpath) => _inner.GetDirectoryContents(subpath);

        public IChangeToken Watch(string filter) => new CancellationChangeToken(_change.Token);

        public void SignalChange()
        {
            var previous = Interlocked.Exchange(ref _change, new CancellationTokenSource());
            previous.Cancel();
            previous.Dispose();
        }

        public void Dispose()
        {
            _change.Dispose();
            _inner.Dispose();
        }
    }
}
