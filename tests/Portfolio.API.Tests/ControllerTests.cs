using System.Reflection;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Identity.Web.Resource;
using NSubstitute;
using Portfolio.API.Controllers;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Models;
using Portfolio.Shared.Repository;
using Portfolio.Shared.Requests.Queries;

namespace Portfolio.API.Tests;

public class CoinControllerTests
{
    private readonly ISender _mediator = Substitute.For<ISender>();

    [Fact]
    public async Task GetByIdAsync_SendsCoinQuery_AndReturnsOk()
    {
        var coin = new CollectibleModel { Id = 5, Description = "1921 Peace Dollar", CollectibleType = CollectibleType.Coin };
        _mediator.Send(Arg.Is<GetCollectibleByIdQuery>(q => q.Id == 5 && q.CollectibleType == CollectibleType.Coin), Arg.Any<CancellationToken>())
            .Returns(coin);

        var result = await new CoinController(_mediator).GetByIdAsync(5);

        Assert.Same(coin, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public void AddCoinAsync_Returns501()
    {
        var result = Assert.IsType<ObjectResult>(new CoinController(_mediator).AddCoinAsync());

        Assert.Equal(StatusCodes.Status501NotImplemented, result.StatusCode);
    }

    [Fact]
    public void UpdateCoin_Returns501()
    {
        var result = Assert.IsType<ObjectResult>(new CoinController(_mediator).UpdateCoin());

        Assert.Equal(StatusCodes.Status501NotImplemented, result.StatusCode);
    }
}

public class CurrencyControllerTests
{
    private readonly ICurrencyDataAccess _data = Substitute.For<ICurrencyDataAccess>();

    [Fact]
    public async Task GetCurrencyAsync_ReturnsAllCurrency()
    {
        var all = new[] { new CurrencyModel() };
        _data.GetAllCurrencyAsync().Returns(all);

        var result = await new CurrencyController(_data).GetCurrencyAsync();

        Assert.Same(all, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task GetCurrencyByIdAsync_PassesId()
    {
        var note = new CurrencyModel();
        _data.GetCurrencyByIdAsync(12L).Returns(note);

        var result = await new CurrencyController(_data).GetCurrencyByIdAsync(12L);

        Assert.Same(note, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public void AddAndUpdate_Return501()
    {
        var controller = new CurrencyController(_data);

        Assert.Equal(StatusCodes.Status501NotImplemented, Assert.IsType<ObjectResult>(controller.AddCurrencyAsync()).StatusCode);
        Assert.Equal(StatusCodes.Status501NotImplemented, Assert.IsType<ObjectResult>(controller.UpdateCurrencyAsync()).StatusCode);
    }
}

public class LookupControllerTests
{
    private readonly ISender _mediator = Substitute.For<ISender>();

    [Fact]
    public async Task DenominationController_ReturnsDenominations()
    {
        var all = new[] { new DenominationModel { Id = 1, Description = "Cent" } };
        _mediator.Send(Arg.Any<GetDenominationsQuery>(), Arg.Any<CancellationToken>()).Returns(all);

        var result = await new DenominationController(_mediator).GetDenominations();

        Assert.Same(all, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task MintController_ReturnsMints()
    {
        var all = new[] { new MintModel { Id = 1, Name = "Philadelphia" } };
        _mediator.Send(Arg.Any<GetMintsQuery>(), Arg.Any<CancellationToken>()).Returns(all);

        var result = await new MintController(_mediator).GetMintsAsync();

        Assert.Same(all, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task MapController_GetMapsAsync_ReturnsMaps()
    {
        var all = new[] { new MapModel { Id = 1 } };
        _mediator.Send(Arg.Any<GetMapsQuery>(), Arg.Any<CancellationToken>()).Returns(all);

        var result = await new MapController(_mediator).GetMapsAsync();

        Assert.Same(all, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task MapController_GetMapByIdAsync_PassesId()
    {
        var map = new MapModel { Id = 3 };
        _mediator.Send(Arg.Is<GetMapByIdQuery>(q => q.Id == 3), Arg.Any<CancellationToken>()).Returns(map);

        var result = await new MapController(_mediator).GetMapByIdAsync(3);

        Assert.Same(map, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public async Task MapController_SearchMapsAsync_SendsSearchText()
    {
        var found = new[] { new MapModel { Id = 5, Year = "1956" } };
        _mediator.Send(Arg.Is<SearchMapsQuery>(q => q.SearchText == "195"), Arg.Any<CancellationToken>()).Returns(found);

        var result = await new MapController(_mediator).SearchMapsAsync("195");

        Assert.Same(found, Assert.IsType<OkObjectResult>(result).Value);
    }

    [Fact]
    public void MapController_SearchMapsAsync_IsGetSearch_WithRequiredBoundedText()
    {
        var method = typeof(MapController).GetMethod(nameof(MapController.SearchMapsAsync))!;
        var text = method.GetParameters().Single();

        Assert.Equal("search", method.GetCustomAttribute<RouteAttribute>()!.Template);
        Assert.NotNull(method.GetCustomAttribute<HttpGetAttribute>());
        Assert.NotNull(text.GetCustomAttribute<FromQueryAttribute>());
        Assert.NotNull(text.GetCustomAttribute<System.ComponentModel.DataAnnotations.RequiredAttribute>());
        Assert.Equal(100, text.GetCustomAttribute<System.ComponentModel.DataAnnotations.MaxLengthAttribute>()!.Length);
    }

    [Fact]
    public void HomeController_Index_ReturnsGreeting()
    {
        var result = Assert.IsType<OkObjectResult>(new HomeController().Index());

        Assert.Equal("Portfolio API Home", result.Value);
    }
}

public class InventoryControllerTests
{
    private readonly ISender _mediator = Substitute.For<ISender>();

    [Fact]
    public async Task GetInventory_SendsPagingWithNoFilters()
    {
        var page = new PaginatedResult<CollectibleModel> { PageNumber = 2, PageSize = 12 };
        _mediator.Send(Arg.Any<GetCollectibleQuery>(), Arg.Any<CancellationToken>()).Returns(page);

        var result = await new InventoryController(_mediator).GetInventory(pageNumber: 2, pageSize: 12);

        Assert.Same(page, Assert.IsType<OkObjectResult>(result.Result).Value);
        await _mediator.Received(1).Send(
            Arg.Is<GetCollectibleQuery>(q => q.PageNumber == 2 && q.PageSize == 12 && q.Denomination == CoinDenomination.All && q.SearchTerm == ""),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetInventory_DefaultsToFirstPageOfNine()
    {
        _mediator.Send(Arg.Any<GetCollectibleQuery>(), Arg.Any<CancellationToken>()).Returns(new PaginatedResult<CollectibleModel>());

        await new InventoryController(_mediator).GetInventory();

        await _mediator.Received(1).Send(Arg.Is<GetCollectibleQuery>(q => q.PageNumber == 1 && q.PageSize == 9), Arg.Any<CancellationToken>());
    }
}

/// <summary>Guards the routing and security attributes so a refactor can't silently drop them.</summary>
public class ControllerAttributeTests
{
    public static TheoryData<Type, string> Controllers => new()
    {
        { typeof(CoinController), "v1/coin" },
        { typeof(CurrencyController), "v1/currency" },
        { typeof(DenominationController), "v1/denomination" },
        { typeof(HomeController), "v1" },
        { typeof(InventoryController), "v1/inventory" },
        { typeof(MapController), "v1/maps" },
        { typeof(MintController), "v1/mint" },
    };

    [Theory]
    [MemberData(nameof(Controllers))]
    public void Controller_HasExpectedRoute(Type controller, string route)
    {
        Assert.Equal(route, controller.GetCustomAttribute<RouteAttribute>()!.Template);
        Assert.NotNull(controller.GetCustomAttribute<ApiControllerAttribute>());
    }

    [Theory]
    [MemberData(nameof(Controllers))]
    public void Controller_RequiresAzureAdScope(Type controller, string _)
    {
        var scope = controller.GetCustomAttribute<RequiredScopeAttribute>();

        Assert.NotNull(scope);
        Assert.Equal(Strings.AzureAdScopes, scope!.RequiredScopesConfigurationKey);
    }

    [Theory]
    [InlineData(typeof(DenominationController), nameof(DenominationController.GetDenominations))]
    [InlineData(typeof(MintController), nameof(MintController.GetMintsAsync))]
    public void LookupEndpoints_AreOutputCachedFor60Seconds(Type controller, string method)
    {
        var cache = controller.GetMethod(method)!.GetCustomAttribute<OutputCacheAttribute>();

        Assert.NotNull(cache);
        Assert.Equal(60, cache!.Duration);
    }
}
