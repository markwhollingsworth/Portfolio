using NSubstitute;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Handlers.Commands;
using Portfolio.Shared.Handlers.Queries;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Interfaces.Collectibles;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.Shared.Requests.Commands;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.Shared.Tests.Handlers;

/// <summary>Each handler should pass its request through to the matching data access call and return the result unchanged.</summary>
public class HandlerTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;
    private readonly ICollectibleDataAccess _collectibles = Substitute.For<ICollectibleDataAccess>();
    private readonly IDenominationDataAccess _denominations = Substitute.For<IDenominationDataAccess>();
    private readonly IGradingCompanyDataAccess _gradingCompanies = Substitute.For<IGradingCompanyDataAccess>();
    private readonly IMapDataAccess _maps = Substitute.For<IMapDataAccess>();
    private readonly IMintDataAccess _mints = Substitute.For<IMintDataAccess>();

    private static CollectibleModel Coin(int id) => new() { Id = id, Description = $"Coin {id}" };

    [Fact]
    public async Task AddCollectibleHandler_SavesRequest_AndReturnsRowsAffected()
    {
        var request = new AddCollectibleRequest { Description = "1909 VDB Cent" };
        _collectibles.SaveCollectibleAsync(request).Returns(1);

        var rows = await new AddCollectibleHandler(_collectibles).Handle(new AddCollectibleCommand(request), Ct);

        Assert.Equal(1, rows);
        await _collectibles.Received(1).SaveCollectibleAsync(request);
    }

    [Fact]
    public async Task GetAllCollectiblesHandler_ReturnsAllCollectibles()
    {
        var all = new[] { Coin(1), Coin(2) };
        _collectibles.GetAllCollectiblesAsync().Returns(all);

        var result = await new GetAllCollectiblesHandler(_collectibles).Handle(new GetAllCollectiblesQuery(), Ct);

        Assert.Same(all, result);
    }

    [Fact]
    public async Task GetCollectibleByIdHandler_PassesIdAndType()
    {
        var coin = Coin(9);
        _collectibles.GetByIdAsync(9, CollectibleType.Coin).Returns(coin);

        var result = await new GetCollectibleByIdHandler(_collectibles).Handle(new GetCollectibleByIdQuery(9, CollectibleType.Coin), Ct);

        Assert.Same(coin, result);
    }

    [Fact]
    public async Task GetCollectibleHandler_PassesQueryThrough()
    {
        var query = new GetCollectibleQuery(new SearchCriteria(2, 9, CoinDenomination.Dollar, "peace"));
        var page = new PaginatedResult<CollectibleModel> { Data = [Coin(3)], PageNumber = 2, PageSize = 9, TotalRecords = 10 };
        _collectibles.GetCollectiblesAsync(query).Returns(page);

        var result = await new GetCollectibleHandler(_collectibles).Handle(query, Ct);

        Assert.Same(page, result);
    }

    [Fact]
    public async Task GetDenominationByIdHandler_PassesId()
    {
        var dime = new DenominationModel { Id = 3, Description = "Dime" };
        _denominations.GetDenominationByIdAsync(3).Returns(dime);

        Assert.Same(dime, await new GetDenominationByIdHandler(_denominations).Handle(new GetDenominationByIdQuery(3), Ct));
    }

    [Fact]
    public async Task GetDenominationsHandler_ReturnsAll()
    {
        var all = new[] { new DenominationModel { Id = 1 } };
        _denominations.GetDenominationsAsync().Returns(all);

        Assert.Same(all, await new GetDenominationsHandler(_denominations).Handle(new GetDenominationsQuery(), Ct));
    }

    [Fact]
    public async Task GetGradingCompanyByIdHandler_PassesId()
    {
        var pcgs = new GradingCompanyModel { Id = 2, Abbreviation = "PCGS" };
        _gradingCompanies.GetGradingCompanyByIdAsync(2).Returns(pcgs);

        Assert.Same(pcgs, await new GetGradingCompanyByIdHandler(_gradingCompanies).Handle(new GetGradingCompanyByIdQuery(2), Ct));
    }

    [Fact]
    public async Task GetMapByIdHandler_PassesId()
    {
        var map = new MapModel { Id = 4 };
        _maps.GetMapByIdAsync(4).Returns(map);

        Assert.Same(map, await new GetMapByIdHandler(_maps).Handle(new GetMapByIdQuery(4), Ct));
    }

    [Fact]
    public async Task GetMapsHandler_ReturnsAll()
    {
        var all = new[] { new MapModel { Id = 1 } };
        _maps.GetMapsAsync().Returns(all);

        Assert.Same(all, await new GetMapsHandler(_maps).Handle(new GetMapsQuery(), Ct));
    }

    [Fact]
    public async Task SearchMapsHandler_PassesSearchText()
    {
        var found = new[] { new MapModel { Id = 5, Year = "1956" } };
        _maps.SearchMapsAsync("195").Returns(found);

        Assert.Same(found, await new SearchMapsHandler(_maps).Handle(new SearchMapsQuery("195"), Ct));
    }

    [Fact]
    public async Task GetMintByIdHandler_PassesId()
    {
        var mint = new MintModel { Id = 8, Name = "New Orleans" };
        _mints.GetMintByIdAsync(8).Returns(mint);

        Assert.Same(mint, await new GetMintByIdHandler(_mints).Handle(new GetMintByIdQuery(8), Ct));
    }

    [Fact]
    public async Task GetMintsHandler_ReturnsAll()
    {
        var all = new[] { new MintModel { Id = 1 } };
        _mints.GetMintsAsync().Returns(all);

        Assert.Same(all, await new GetMintsHandler(_mints).Handle(new GetMintsQuery(), Ct));
    }

    [Fact]
    public async Task Handlers_ReturnNull_WhenDataAccessReturnsNull()
    {
        _maps.GetMapByIdAsync(Arg.Any<int>()).Returns((MapModel?)null);
        _mints.GetMintsAsync().Returns((IEnumerable<MintModel>?)null);

        Assert.Null(await new GetMapByIdHandler(_maps).Handle(new GetMapByIdQuery(1), Ct));
        Assert.Null(await new GetMintsHandler(_mints).Handle(new GetMintsQuery(), Ct));
    }

    [Fact]
    public async Task AddCollectibleImageHandler_RecordsThePhoto()
    {
        _collectibles.AddImageAsync(7, "https://example.test/a.jpg").Returns(true);

        Assert.True(await new AddCollectibleImageHandler(_collectibles).Handle(new AddCollectibleImageCommand(7, "https://example.test/a.jpg"), Ct));
        await _collectibles.Received(1).AddImageAsync(7, "https://example.test/a.jpg");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UpdateCollectibleHandler_SavesTheChanges(bool updated)
    {
        var request = new UpdateCollectibleRequest { Id = 202, Description = "1921 Peace Dollar" };
        _collectibles.UpdateCollectibleAsync(request).Returns(updated);

        Assert.Equal(updated, await new UpdateCollectibleHandler(_collectibles).Handle(new UpdateCollectibleCommand(request), Ct));
        await _collectibles.Received(1).UpdateCollectibleAsync(request);
    }

    [Fact]
    public async Task GetCollectibleForEditHandler_LoadsTheCoin_OrNull()
    {
        var request = new UpdateCollectibleRequest { Id = 202, Description = "1921 Peace Dollar" };
        _collectibles.GetForEditAsync(202).Returns(request);

        Assert.Same(request, await new GetCollectibleForEditHandler(_collectibles).Handle(new GetCollectibleForEditQuery(202), Ct));
        Assert.Null(await new GetCollectibleForEditHandler(_collectibles).Handle(new GetCollectibleForEditQuery(9), Ct));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeleteCollectibleHandler_DeletesTheCollectible(bool deleted)
    {
        _collectibles.DeleteAsync(202).Returns(deleted);

        Assert.Equal(deleted, await new DeleteCollectibleHandler(_collectibles).Handle(new DeleteCollectibleCommand(202), Ct));
        await _collectibles.Received(1).DeleteAsync(202);
    }

    [Fact]
    public async Task GetCollectibleImagesHandler_ReturnsThePhotos()
    {
        IReadOnlyList<string> images = ["https://example.test/a.jpg", "https://example.test/b.jpg"];
        _collectibles.GetImagesAsync(7).Returns(images);

        Assert.Same(images, await new GetCollectibleImagesHandler(_collectibles).Handle(new GetCollectibleImagesQuery(7), Ct));
    }

    [Fact]
    public async Task GetGradingCompaniesHandler_ReturnsAllGradingCompanies()
    {
        var all = new[] { new GradingCompanyModel { Id = 1, Abbreviation = "PCGS" } };
        _gradingCompanies.GetGradingCompaniesAsync().Returns(all);

        Assert.Same(all, await new GetGradingCompaniesHandler(_gradingCompanies).Handle(new GetGradingCompaniesQuery(), Ct));
    }
}
