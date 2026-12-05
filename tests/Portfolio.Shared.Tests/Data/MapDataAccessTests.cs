using System.Configuration;
using Portfolio.Shared.DataAccess;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Tests.TestHelpers;

namespace Portfolio.Shared.Tests.Data;

public sealed class MapDataAccessTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("portfolio-maps-").FullName;
    private readonly ListLogger<IMapDataAccess> _logger = new();

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private MapDataAccess Create(string? json)
    {
        var path = Path.Combine(_dir, "maps.json");
        if (json != null) File.WriteAllText(path, json);
        return new MapDataAccess(_logger, TestConfiguration.Create(mapDataLocation: path));
    }

    private const string TwoMaps = """
        [
          { "Id": 1, "Year": "1956", "Month": "June", "Description": "Highway Map", "Url": "https://example/1" },
          { "Id": 2, "Year": "1971", "Description": "Interstate progress", "Url": "https://example/2" }
        ]
        """;

    [Fact]
    public async Task GetMapsAsync_ReadsAllMapsFromFile()
    {
        var maps = (await Create(TwoMaps).GetMapsAsync())!.ToList();

        Assert.Equal(2, maps.Count);
        Assert.Equal("June", maps[0].Month);
        Assert.Equal("Interstate progress", maps[1].Description);
    }

    [Fact]
    public async Task GetMapByIdAsync_ReturnsMatchingMap()
    {
        var map = await Create(TwoMaps).GetMapByIdAsync(2);

        Assert.NotNull(map);
        Assert.Equal("1971", map!.Year);
    }

    [Fact]
    public async Task GetMapByIdAsync_ReturnsNull_WhenIdNotFound()
    {
        Assert.Null(await Create(TwoMaps).GetMapByIdAsync(99));
    }

    [Fact]
    public async Task GetMapsAsync_ReturnsNull_AndLogsError_WhenFileIsMissing()
    {
        var maps = await Create(json: null).GetMapsAsync();

        Assert.Null(maps);
        Assert.True(_logger.HasErrors);
    }

    [Fact]
    public async Task GetMapByIdAsync_ReturnsNull_AndLogsError_WhenJsonIsInvalid()
    {
        var map = await Create("{ not json").GetMapByIdAsync(1);

        Assert.Null(map);
        Assert.True(_logger.HasErrors);
    }

    [Fact]
    public async Task GetMapsAsync_ReturnsNull_WhenLocationIsBlank()
    {
        var access = new MapDataAccess(_logger, TestConfiguration.Create(mapDataLocation: " "));

        Assert.Null(await access.GetMapsAsync());
        Assert.Null(await access.GetMapByIdAsync(1));
        Assert.False(_logger.HasErrors);
    }

    [Fact]
    public void Constructor_Throws_WhenMapDataLocationIsNotConfigured()
    {
        Assert.Throws<ConfigurationErrorsException>(() => new MapDataAccess(_logger, TestConfiguration.Create(mapDataLocation: null)));
    }
}
