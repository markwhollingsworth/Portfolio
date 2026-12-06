using Portfolio.Shared.Enums;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Interfaces.Collectibles;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.UI.Services;

namespace Portfolio.UI.Tests.Services;

public class PortfolioServiceTests
{
    private readonly ICollectibleDataAccess _collectibles = Substitute.For<ICollectibleDataAccess>();
    private readonly IDenominationDataAccess _denominations = Substitute.For<IDenominationDataAccess>();
    private readonly IMapDataAccess _maps = Substitute.For<IMapDataAccess>();
    private readonly IMintDataAccess _mints = Substitute.For<IMintDataAccess>();
    private readonly IGradingCompanyDataAccess _gradingCompanies = Substitute.For<IGradingCompanyDataAccess>();

    private PortfolioService CreateService() => new(_collectibles, _denominations, _maps, _mints, _gradingCompanies);

    [Fact]
    public async Task AddCollectibleAsync_SavesRequest()
    {
        var request = new AddCollectibleRequest { Description = "1909 VDB Cent" };
        _collectibles.SaveCollectibleAsync(request).Returns(1);

        Assert.Equal(1, await CreateService().AddCollectibleAsync(request));
    }

    [Fact]
    public async Task CollectibleQueries_PassThroughToDataAccess()
    {
        var coin = new CollectibleModel { Id = 4, Description = "1921 Peace Dollar" };
        var all = new[] { coin };
        var page = new PaginatedResult<CollectibleModel> { Data = all, PageNumber = 1, PageSize = 9, TotalRecords = 1 };
        var criteria = new SearchCriteria(1, 9, CoinDenomination.Dollar, "peace");
        _collectibles.GetAllCollectiblesAsync().Returns(all);
        _collectibles.GetByIdAsync(4, CollectibleType.Coin).Returns(coin);
        _collectibles.GetCollectiblesAsync(Arg.Is<Portfolio.Shared.Requests.Queries.GetCollectibleQuery>(q =>
            q.PageNumber == 1 && q.PageSize == 9 && q.Denomination == CoinDenomination.Dollar && q.SearchTerm == "peace")).Returns(page);
        var service = CreateService();

        Assert.Same(all, await service.GetAllCollectiblesAsync());
        Assert.Same(all, await service.GetCollectiblesAsync());
        Assert.Same(coin, await service.GetCollectibleByIdAsync(4, CollectibleType.Coin));
        Assert.Same(page, await service.GetCollectiblesAsync(criteria));
    }

    [Fact]
    public async Task LookupQueries_PassThroughToDataAccess()
    {
        var dime = new DenominationModel { Id = 3, Description = "Dime" };
        var denominations = new[] { dime };
        var pcgs = new GradingCompanyModel { Id = 2, Abbreviation = "PCGS" };
        var map = new MapModel { Id = 7 };
        var maps = new[] { map };
        var mint = new MintModel { Id = 1, Name = "Philadelphia" };
        var mints = new[] { mint };
        _denominations.GetDenominationByIdAsync(3).Returns(dime);
        _denominations.GetDenominationsAsync().Returns(denominations);
        _gradingCompanies.GetGradingCompanyByIdAsync(2).Returns(pcgs);
        _maps.GetMapByIdAsync(7).Returns(map);
        _maps.GetMapsAsync().Returns(maps);
        _mints.GetMintByIdAsync(1).Returns(mint);
        _mints.GetMintsAsync().Returns(mints);
        var service = CreateService();

        Assert.Same(dime, await service.GetDenominationByIdAsync(3));
        Assert.Same(denominations, await service.GetDenominationsAsync());
        Assert.Same(pcgs, await service.GetGradingCompanyByIdAsync(2));
        Assert.Same(map, await service.GetMapByIdAsync(7));
        Assert.Same(maps, await service.GetMapsAsync());
        Assert.Same(mint, await service.GetMintByIdAsync(1));
        Assert.Same(mints, await service.GetMintsAsync());
    }

    [Fact]
    public async Task SearchMapsAsync_PassesSearchTextToDataAccess()
    {
        var found = new[] { new MapModel { Id = 1, Year = "1956" } };
        _maps.SearchMapsAsync("195").Returns(found);

        Assert.Same(found, await CreateService().SearchMapsAsync("195"));
    }

    [Fact]
    public async Task SearchMapsAsync_SendsEmptyText_WhenSearchTextIsNull()
    {
        await CreateService().SearchMapsAsync(null);

        await _maps.Received(1).SearchMapsAsync("");
    }

    [Fact]
    public async Task CollectibleImages_PassThroughToDataAccess()
    {
        IReadOnlyList<string> images = ["https://example.test/a.jpg"];
        _collectibles.GetImagesAsync(7).Returns(images);
        _collectibles.AddImageAsync(7, "https://example.test/b.jpg").Returns(true);
        var service = CreateService();

        Assert.Same(images, await service.GetCollectibleImagesAsync(7));
        Assert.True(await service.AddCollectibleImageAsync(7, "https://example.test/b.jpg"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UpdateCollectibleAsync_PassesThroughToDataAccess(bool updated)
    {
        var request = new UpdateCollectibleRequest { Id = 202, Description = "1921 Peace Dollar" };
        _collectibles.UpdateCollectibleAsync(request).Returns(updated);

        Assert.Equal(updated, await CreateService().UpdateCollectibleAsync(request));
        await _collectibles.Received(1).UpdateCollectibleAsync(request);
    }

    [Fact]
    public async Task GetCollectibleForEditAsync_PassesThroughToDataAccess()
    {
        var request = new UpdateCollectibleRequest { Id = 202, Description = "1921 Peace Dollar" };
        _collectibles.GetForEditAsync(202).Returns(request);

        Assert.Same(request, await CreateService().GetCollectibleForEditAsync(202));
        Assert.Null(await CreateService().GetCollectibleForEditAsync(3));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeleteCollectibleAsync_PassesThroughToDataAccess(bool deleted)
    {
        _collectibles.DeleteAsync(202).Returns(deleted);

        Assert.Equal(deleted, await CreateService().DeleteCollectibleAsync(202));
        await _collectibles.Received(1).DeleteAsync(202);
    }

    [Fact]
    public async Task GetGradingCompaniesAsync_PassesThroughToDataAccess()
    {
        var all = new[] { new GradingCompanyModel { Id = 1, Abbreviation = "NGC" } };
        _gradingCompanies.GetGradingCompaniesAsync().Returns(all);

        Assert.Same(all, await CreateService().GetGradingCompaniesAsync());
    }
}
