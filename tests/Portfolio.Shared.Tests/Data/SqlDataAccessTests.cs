using System.Configuration;
using System.Data;
using Portfolio.Shared.Configuration;
using Portfolio.Shared.DataAccess;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Interfaces.Collectibles;
using Portfolio.Shared.Models;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.Shared.Requests.Queries;
using Portfolio.Shared.Tests.TestHelpers;

namespace Portfolio.Shared.Tests.Data;

/// <summary>
/// The SQL data access classes open their own SqlConnection, so their queries need a real database
/// (integration tests). These unit tests cover what does not: configuration handling, and the
/// documented fallbacks when a database call fails. An empty connection string makes every call
/// fail immediately, without any network access.
/// </summary>
public class SqlDataAccessTests
{
    [Fact]
    public void DataAccessConfiguration_ReadsSettings()
    {
        var logger = new ListLogger<SqlDataAccessTests>();
        var config = new DataAccessConfiguration(logger, TestConfiguration.Create(connectionString: "Server=x", commandTimeout: "45"));

        Assert.Same(logger, config.Logger);
        Assert.Equal("Server=x", config.ConnectionString);
        Assert.Equal(45, config.CommandTimeout);
        Assert.Equal(CommandType.StoredProcedure, config.CommandType);
    }

    [Fact]
    public void DataAccessConfiguration_Throws_WhenConnectionStringMissing()
    {
        Assert.Throws<ConfigurationErrorsException>(() =>
            new DataAccessConfiguration(new ListLogger<SqlDataAccessTests>(), TestConfiguration.Create(connectionString: null)));
    }

    [Fact]
    public void DataAccessConfiguration_Throws_WhenCommandTimeoutMissing()
    {
        Assert.Throws<ConfigurationErrorsException>(() =>
            new DataAccessConfiguration(new ListLogger<SqlDataAccessTests>(), TestConfiguration.Create(commandTimeout: null)));
    }

    [Fact]
    public async Task CollectibleDataAccess_GetByIdAsync_ReturnsNull_AndLogsError_OnFailure()
    {
        var logger = new ListLogger<CollectibleDataAccess>();

        var result = await new CollectibleDataAccess(logger, TestConfiguration.Create()).GetByIdAsync(1, CollectibleType.Coin);

        Assert.Null(result);
        Assert.True(logger.HasErrors);
    }

    [Fact]
    public async Task CollectibleDataAccess_GetAllCollectiblesAsync_ReturnsEmpty_AndLogsError_OnFailure()
    {
        var logger = new ListLogger<CollectibleDataAccess>();

        var result = await new CollectibleDataAccess(logger, TestConfiguration.Create()).GetAllCollectiblesAsync();

        Assert.Empty(result);
        Assert.True(logger.HasErrors);
    }

    [Fact]
    public async Task CollectibleDataAccess_GetCollectiblesAsync_ReturnsEmptyPage_AndLogsError_OnFailure()
    {
        var logger = new ListLogger<CollectibleDataAccess>();
        var query = new GetCollectibleQuery(new SearchCriteria(1, 9, CoinDenomination.All, "morgan"));

        var result = await new CollectibleDataAccess(logger, TestConfiguration.Create()).GetCollectiblesAsync(query);

        Assert.Empty(result.Data);
        Assert.Equal(0, result.TotalRecords);
        Assert.True(logger.HasErrors);
    }

    [Fact]
    public async Task CollectibleDataAccess_SaveCollectibleAsync_ReturnsZero_AndLogsError_OnFailure()
    {
        var logger = new ListLogger<CollectibleDataAccess>();

        var rows = await new CollectibleDataAccess(logger, TestConfiguration.Create()).SaveCollectibleAsync(new AddCollectibleRequest());

        Assert.Equal(0, rows);
        Assert.True(logger.HasErrors);
    }

    [Fact]
    public async Task CollectibleDataAccess_SaveCollectibleAsync_Throws_WhenRequestIsNull()
    {
        var access = new CollectibleDataAccess(new ListLogger<CollectibleDataAccess>(), TestConfiguration.Create());

        await Assert.ThrowsAsync<ArgumentNullException>(() => access.SaveCollectibleAsync(null!));
    }

    [Fact]
    public async Task CurrencyDataAccess_ReturnsNull_AndLogsErrors_OnFailure()
    {
        var logger = new ListLogger<ICurrencyDataAccess>();
        var access = new CurrencyDataAccess(logger, TestConfiguration.Create());

        Assert.Null(await access.GetAllCurrencyAsync());
        Assert.Null(await access.GetCurrencyByIdAsync(1));
        Assert.Equal(2, logger.Entries.Count(e => e.Level == Microsoft.Extensions.Logging.LogLevel.Error));
    }

    [Fact]
    public async Task DenominationDataAccess_ReturnsNull_AndLogsErrors_OnFailure()
    {
        var logger = new ListLogger<IDenominationDataAccess>();
        var access = new DenominationDataAccess(logger, TestConfiguration.Create());

        Assert.Null(await access.GetDenominationsAsync());
        Assert.Null(await access.GetDenominationByIdAsync(1));
        Assert.Equal(2, logger.Entries.Count(e => e.Level == Microsoft.Extensions.Logging.LogLevel.Error));
    }

    [Fact]
    public async Task GradingCompanyDataAccess_ReturnsNull_AndLogsError_OnFailure()
    {
        var logger = new ListLogger<IGradingCompanyDataAccess>();

        Assert.Null(await new GradingCompanyDataAccess(logger, TestConfiguration.Create()).GetGradingCompanyByIdAsync(1));
        Assert.True(logger.HasErrors);
    }

    [Fact]
    public async Task MintDataAccess_ReturnsNull_AndLogsErrors_OnFailure()
    {
        var logger = new ListLogger<IMintDataAccess>();
        var access = new MintDataAccess(logger, TestConfiguration.Create());

        Assert.Null(await access.GetMintsAsync());
        Assert.Null(await access.GetMintByIdAsync(1));
        Assert.Equal(2, logger.Entries.Count(e => e.Level == Microsoft.Extensions.Logging.LogLevel.Error));
    }

    [Fact]
    public async Task CollectibleDataAccess_AddImageAsync_ReturnsFalse_AndLogsError_OnFailure()
    {
        var logger = new ListLogger<CollectibleDataAccess>();

        var saved = await new CollectibleDataAccess(logger, TestConfiguration.Create()).AddImageAsync(7, "https://example.test/a.jpg");

        Assert.False(saved);
        Assert.True(logger.HasErrors);
    }

    [Fact]
    public async Task CollectibleDataAccess_GetImagesAsync_ReturnsEmpty_AndLogsError_OnFailure()
    {
        var logger = new ListLogger<CollectibleDataAccess>();

        var images = await new CollectibleDataAccess(logger, TestConfiguration.Create()).GetImagesAsync(7);

        Assert.Empty(images);
        Assert.True(logger.HasErrors);
    }

    [Fact]
    public async Task GradingCompanyDataAccess_GetGradingCompaniesAsync_ReturnsNull_AndLogsError_OnFailure()
    {
        var logger = new ListLogger<IGradingCompanyDataAccess>();

        var result = await new GradingCompanyDataAccess(logger, TestConfiguration.Create()).GetGradingCompaniesAsync();

        Assert.Null(result);
        Assert.True(logger.HasErrors);
    }
}
