using Microsoft.Extensions.Logging;
using Portfolio.Shared.DataAccess;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Tests.TestHelpers;

namespace Portfolio.Shared.Tests.Data;

/// <summary>
/// MapDataAccess reads dbo.Map through stored procedures, so its queries need a real database
/// (StoredProcedureContractTests checks the procedure names and parameters against Portfolio.Database).
/// These tests cover the documented fallbacks. An empty connection string makes every call fail at once.
/// </summary>
public class MapDataAccessTests
{
    private readonly ListLogger<IMapDataAccess> _logger = new();

    private MapDataAccess Create() => new(_logger, TestConfiguration.Create());

    private int ErrorCount => _logger.Entries.Count(e => e.Level == LogLevel.Error);

    [Fact]
    public async Task GetMapsAsync_ReturnsNull_AndLogsError_OnFailure()
    {
        Assert.Null(await Create().GetMapsAsync());
        Assert.Equal(1, ErrorCount);
    }

    [Fact]
    public async Task GetMapByIdAsync_ReturnsNull_AndLogsError_OnFailure()
    {
        Assert.Null(await Create().GetMapByIdAsync(8));
        Assert.Equal(1, ErrorCount);
    }

    [Fact]
    public async Task SearchMapsAsync_ReturnsNull_AndLogsError_OnFailure()
    {
        Assert.Null(await Create().SearchMapsAsync("1956"));
        Assert.Equal(1, ErrorCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SearchMapsAsync_ReturnsEmpty_WithoutQueryingTheDatabase_WhenTextIsBlank(string searchText)
    {
        var maps = await Create().SearchMapsAsync(searchText);

        Assert.NotNull(maps);
        Assert.Empty(maps);
        Assert.Equal(0, ErrorCount);
    }

    [Fact]
    public void Constructor_RequiresTheDatabaseSettings()
    {
        Assert.Throws<System.Configuration.ConfigurationErrorsException>(() =>
            new MapDataAccess(_logger, TestConfiguration.Create(connectionString: null)));
    }
}
