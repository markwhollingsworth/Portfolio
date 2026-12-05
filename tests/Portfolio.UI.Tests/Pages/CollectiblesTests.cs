using Microsoft.JSInterop;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.UI.Pages;
using Portfolio.UI.Tests.TestHelpers;
using CollectiblesPage = Portfolio.UI.Pages.Collectibles.Collectibles;

namespace Portfolio.UI.Tests.Pages;

public class CollectiblesTests : UiTestContext
{
    private static CollectibleModel Coin(int id, string description = "", bool isForSale = true, string? imageUrl = null) => new()
    {
        Id = id,
        Description = string.IsNullOrEmpty(description) ? $"Coin {id}" : description,
        CollectibleType = CollectibleType.Coin,
        ListPrice = 12.5m,
        Quantity = 2,
        IsForSale = isForSale,
        ImageUrl = imageUrl,
    };

    private static PaginatedResult<CollectibleModel> Page(int pageNumber, int totalRecords, params CollectibleModel[] items) =>
        new() { Data = items, PageNumber = pageNumber, PageSize = 9, TotalRecords = totalRecords };

    private void Returns(PaginatedResult<CollectibleModel>? result) =>
        Portfolio.GetCollectiblesAsync(Arg.Any<SearchCriteria>()).Returns(result);

    [Fact]
    public void ShowsLoadingIndicator_UntilCollectiblesArrive()
    {
        var pending = new TaskCompletionSource<PaginatedResult<CollectibleModel>?>();
        Portfolio.GetCollectiblesAsync(Arg.Any<SearchCriteria>()).Returns(pending.Task);

        var cut = Render<CollectiblesPage>();

        var loading = cut.FindComponent<LoadingIndicator>();
        Assert.Equal("Loading collectibles…", loading.Instance.Text);

        pending.SetResult(Page(1, 1, Coin(1)));

        cut.WaitForAssertion(() => Assert.Empty(cut.FindComponents<LoadingIndicator>()));
    }

    [Fact]
    public void FirstLoad_RequestsFirstPageOfNine_WithNoFilters()
    {
        Returns(Page(1, 0));

        Render<CollectiblesPage>();

        Portfolio.Received(1).GetCollectiblesAsync(Arg.Is<SearchCriteria>(c =>
            c.PageNumber == 1 && c.PageSize == 9 && c.Denomination == CoinDenomination.All && c.SearchTerm == ""));
    }

    [Fact]
    public void RendersEachCollectible_WithPlaceholderImage_PriceAndLink()
    {
        Returns(Page(1, 2, Coin(1, "1921 Peace Dollar"), Coin(2, "1909 VDB Cent")));

        var cut = Render<CollectiblesPage>();

        var products = cut.FindAll(".product");
        Assert.Equal(2, products.Count);
        Assert.All(cut.FindAll(".product-thumb-info-image img"), img => Assert.Equal("img/no-image.svg", img.GetAttribute("src")));
        Assert.Contains("1921 Peace Dollar", products[0].TextContent);
        Assert.Contains(12.5m.ToString("C2"), products[0].TextContent);
        Assert.Contains("2 In Stock", products[0].TextContent);
        Assert.Contains(cut.FindAll("a"), a => a.GetAttribute("href") == "/collectible/1/1");
    }

    [Fact]
    public void InitializesJsPlugins_OnlyWhenThereAreCollectibles()
    {
        Returns(Page(1, 1, Coin(1)));

        Render<CollectiblesPage>();

        JSInterop.VerifyInvoke("initializeAllPlugins");
    }

    [Fact]
    public void ChangingPage_ScrollsToTop_ButFirstLoadDoesNot()
    {
        Returns(Page(1, 30, Coin(1)));
        var cut = Render<CollectiblesPage>();
        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier == "scrollTo");

        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "2").Click();

        var scroll = Assert.Single(JSInterop.Invocations, i => i.Identifier == "scrollTo");
        Assert.Equal(new object?[] { 0, 0 }, scroll.Arguments);
    }

    [Fact]
    public void PluginInitFailure_DoesNotBreakPaging()
    {
        JSInterop.SetupVoid("initializeAllPlugins").SetException(new JSException("plugin failed"));
        Returns(Page(1, 30, Coin(1)));
        var cut = Render<CollectiblesPage>();
        Portfolio.ClearReceivedCalls();

        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "2").Click();

        Portfolio.Received(1).GetCollectiblesAsync(Arg.Is<SearchCriteria>(c => c.PageNumber == 2));
    }

    [Fact]
    public void ShowsNoResultsMessage_AndSkipsJs_WhenEmpty()
    {
        Returns(Page(1, 0));

        var cut = Render<CollectiblesPage>();

        Assert.Contains("We couldn’t find anything matching your search", cut.Markup);
        Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier == "initializeAllPlugins");
    }

    [Fact]
    public void ShowsNoResultsMessage_WhenServiceReturnsNull()
    {
        Returns(null);

        Assert.Contains("We couldn’t find anything matching your search", Render<CollectiblesPage>().Markup);
    }

    [Fact]
    public void ShowsNoResultsMessage_WhenServiceThrows()
    {
        Portfolio.GetCollectiblesAsync(Arg.Any<SearchCriteria>()).Returns<PaginatedResult<CollectibleModel>?>(_ => throw new InvalidOperationException("db down"));

        Assert.Contains("We couldn’t find anything matching your search", Render<CollectiblesPage>().Markup);
    }

    [Fact]
    public void Search_ReloadsWithSearchTerm_AndShowsClearButtons()
    {
        Returns(Page(1, 1, Coin(1, "Morgan Dollar")));
        var cut = Render<CollectiblesPage>();
        Assert.Empty(cut.FindAll("button[title='Clear search']"));

        cut.Find("input[placeholder='Search...']").Input("morgan");

        Portfolio.Received().GetCollectiblesAsync(Arg.Is<SearchCriteria>(c => c.SearchTerm == "morgan" && c.PageNumber == 1));
        Assert.NotNull(cut.Find("button[title='Clear search']"));
        Assert.Contains("Clear All Filters", cut.Markup);
    }

    [Fact]
    public void Search_HidesItemsWhoseDescriptionDoesNotMatch()
    {
        Returns(Page(1, 2, Coin(1, "Morgan Dollar"), Coin(2, "Buffalo Nickel")));
        var cut = Render<CollectiblesPage>();

        cut.Find("input[placeholder='Search...']").Input("morgan");

        var product = Assert.Single(cut.FindAll(".product"));
        Assert.Contains("Morgan Dollar", product.TextContent);
    }

    [Fact]
    public void ClearAllFilters_ResetsSearch_AndReloads()
    {
        Returns(Page(1, 1, Coin(1, "Morgan Dollar")));
        var cut = Render<CollectiblesPage>();
        cut.Find("input[placeholder='Search...']").Input("morgan");
        Portfolio.ClearReceivedCalls();

        cut.FindAll("button").Single(b => b.TextContent.Contains("Clear All Filters")).Click();

        Portfolio.Received(1).GetCollectiblesAsync(Arg.Is<SearchCriteria>(c => c.SearchTerm == "" && c.Denomination == CoinDenomination.All));
        Assert.Equal("", cut.Find("input[placeholder='Search...']").GetAttribute("value"));
        Assert.DoesNotContain("Clear All Filters", cut.Markup);
    }

    [Theory]
    [InlineData("Cent", CoinDenomination.Cent)]
    [InlineData("Nickel", CoinDenomination.Nickel)]
    [InlineData("Dime", CoinDenomination.Dime)]
    [InlineData("Quarter", CoinDenomination.Quarter)]
    [InlineData("Half Dollar", CoinDenomination.HalfDollar)]
    [InlineData("Dollar", CoinDenomination.Dollar)]
    public void DenominationLink_FiltersByDenomination_AndMarksItActive(string label, CoinDenomination denomination)
    {
        Returns(Page(1, 1, Coin(1)));
        var cut = Render<CollectiblesPage>();

        ClickLink(cut, "Coins");
        ClickLink(cut, "United States");
        ClickLink(cut, label);

        Portfolio.Received(1).GetCollectiblesAsync(Arg.Is<SearchCriteria>(c => c.Denomination == denomination && c.PageNumber == 1));
        cut.WaitForAssertion(() => Assert.Contains("active", FindLink(cut, label).ClassName));
        Assert.Contains("Clear All Filters", cut.Markup);
    }

    [Fact]
    public void CollapsingCoins_ClearsDenominationFilter()
    {
        Returns(Page(1, 1, Coin(1)));
        var cut = Render<CollectiblesPage>();
        ClickLink(cut, "Coins");
        ClickLink(cut, "United States");
        ClickLink(cut, "Dime");
        Portfolio.ClearReceivedCalls();

        ClickLink(cut, "Coins");

        Portfolio.Received(1).GetCollectiblesAsync(Arg.Is<SearchCriteria>(c => c.Denomination == CoinDenomination.All));
        Assert.DoesNotContain(cut.FindAll("a"), a => a.TextContent.Trim() == "United States");
    }

    [Fact]
    public void CollapsingUnitedStates_ClearsDenominationFilter()
    {
        Returns(Page(1, 1, Coin(1)));
        var cut = Render<CollectiblesPage>();
        ClickLink(cut, "Coins");
        ClickLink(cut, "United States");
        ClickLink(cut, "Dime");
        Portfolio.ClearReceivedCalls();

        ClickLink(cut, "United States");

        Portfolio.Received(1).GetCollectiblesAsync(Arg.Is<SearchCriteria>(c => c.Denomination == CoinDenomination.All));
        Assert.DoesNotContain(cut.FindAll("a"), a => a.TextContent.Trim() == "Dime");
    }

    [Fact]
    public void Pagination_IsHidden_ForASinglePage()
    {
        Returns(Page(1, 9, Coin(1)));

        Assert.Empty(Render<CollectiblesPage>().FindAll(".pagination"));
    }

    [Fact]
    public void Pagination_ShowsPageNumbers_AndItemRange()
    {
        Returns(Page(1, 30, Coin(1)));

        var cut = Render<CollectiblesPage>();

        Assert.Equal(["1", "2", "3", "4"], PageLinks(cut));
        Assert.Contains("Showing 1 - 9 of 30 items", cut.Markup);
        Assert.Contains("disabled", cut.FindAll(".pagination .page-item")[0].ClassName);
    }

    [Fact]
    public void Pagination_ShowsEllipsesAndEndPages_FromTheMiddle()
    {
        Returns(Page(5, 90, Coin(1)));

        var cut = Render<CollectiblesPage>();

        Assert.Equal(["1", "3", "4", "5", "6", "7", "10"], PageLinks(cut));
        Assert.Equal(2, cut.FindAll(".pagination span.page-link").Count(s => s.TextContent == "..."));
        Assert.Contains("Showing 37 - 45 of 90 items", cut.Markup);
    }

    [Fact]
    public void ClickingPageNumber_LoadsThatPage()
    {
        Returns(Page(1, 30, Coin(1)));
        var cut = Render<CollectiblesPage>();
        Returns(Page(3, 30, Coin(20)));

        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "3").Click();

        Portfolio.Received(1).GetCollectiblesAsync(Arg.Is<SearchCriteria>(c => c.PageNumber == 3));
        Assert.Contains("active", cut.FindAll(".pagination .page-item").Single(li => li.TextContent.Trim() == "3").ClassName);
    }

    [Fact]
    public void ClickingCurrentPage_DoesNotReload()
    {
        Returns(Page(1, 30, Coin(1)));
        var cut = Render<CollectiblesPage>();
        Portfolio.ClearReceivedCalls();

        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "1").Click();

        Portfolio.DidNotReceive().GetCollectiblesAsync(Arg.Any<SearchCriteria>());
    }

    [Fact]
    public void NextAndPrevious_MoveOnePage()
    {
        Returns(Page(2, 30, Coin(1)));
        var cut = Render<CollectiblesPage>();
        Portfolio.ClearReceivedCalls();

        Arrows(cut)[1].Click();
        Portfolio.Received(1).GetCollectiblesAsync(Arg.Is<SearchCriteria>(c => c.PageNumber == 3));

        Returns(Page(2, 30, Coin(1)));
        Arrows(cut)[0].Click();
        Portfolio.Received(1).GetCollectiblesAsync(Arg.Is<SearchCriteria>(c => c.PageNumber == 1));
    }

    [Fact]
    public void Previous_OnFirstPage_AndNext_OnLastPage_DoNothing()
    {
        Returns(Page(1, 9 * 2, Coin(1)));
        var cut = Render<CollectiblesPage>();
        Portfolio.ClearReceivedCalls();
        Arrows(cut)[0].Click();

        Returns(Page(2, 9 * 2, Coin(1)));
        cut.FindAll(".pagination a.page-link").Single(a => a.TextContent == "2").Click();
        Portfolio.ClearReceivedCalls();
        Arrows(cut)[1].Click();

        Portfolio.DidNotReceive().GetCollectiblesAsync(Arg.Any<SearchCriteria>());
    }

    [Fact]
    public void ToggleFavorite_SwitchesHeartIcon()
    {
        Returns(Page(1, 1, Coin(1)));
        var cut = Render<CollectiblesPage>();
        Assert.NotNull(cut.Find(".product i.far.fa-heart"));

        cut.Find(".product i.fa-heart").ParentElement!.Click();
        Assert.NotNull(cut.Find(".product i.fas.fa-heart"));

        cut.Find(".product i.fa-heart").ParentElement!.Click();
        Assert.NotNull(cut.Find(".product i.far.fa-heart"));
    }

    [Fact]
    public void AddToCart_AndQuickView_AreHarmlessNoOps()
    {
        Returns(Page(1, 1, Coin(1)));
        var cut = Render<CollectiblesPage>();

        cut.Find("a.addtocart-btn").Click();
        cut.Find("a.quick-view").Click();

        Assert.Single(cut.FindAll(".product"));
    }

    [Fact]
    public void HidesAddToCart_ForItemsNotForSale()
    {
        Returns(Page(1, 2, Coin(1, "For sale"), Coin(2, "In the collection", isForSale: false)));
        var cut = Render<CollectiblesPage>();

        var products = cut.FindAll(".product");
        Assert.Single(products[0].QuerySelectorAll("a.addtocart-btn"));
        Assert.Empty(products[1].QuerySelectorAll("a.addtocart-btn"));
    }

    [Fact]
    public void ShowsTheFirstPhoto_WhenAnItemHasOne()
    {
        Returns(Page(1, 2, Coin(1, imageUrl: "https://example.test/coins/1/a.jpg"), Coin(2)));
        var cut = Render<CollectiblesPage>();

        var images = cut.FindAll(".product-thumb-info-image img");
        Assert.Equal("https://example.test/coins/1/a.jpg", images[0].GetAttribute("src"));
        Assert.Equal("img/no-image.svg", images[1].GetAttribute("src"));
    }

    [Fact]
    public void AddCollectibleButton_IsShownOnlyToTheOwner()
    {
        Returns(Page(1, 1, Coin(1)));

        Assert.Empty(Render<CollectiblesPage>().FindAll("#addCollectibleLink"));

        SignInAsAdmin();
        Assert.Equal("/collectible/add", Render<CollectiblesPage>().Find("#addCollectibleLink").GetAttribute("href"));
    }

    [Fact]
    public void AddCollectibleButton_IsHiddenFromOtherSignedInUsers()
    {
        Returns(Page(1, 1, Coin(1)));
        SignInAsSomeoneElse();

        Assert.Empty(Render<CollectiblesPage>().FindAll("#addCollectibleLink"));
    }

    private static List<AngleSharp.Dom.IElement> Arrows(IRenderedComponent<CollectiblesPage> cut) =>
        cut.FindAll(".pagination a.page-link").Where(a => a.QuerySelector("i") != null).ToList();

    private static string[] PageLinks(IRenderedComponent<CollectiblesPage> cut) =>
        cut.FindAll(".pagination a.page-link").Select(a => a.TextContent.Trim()).Where(t => t.Length > 0).ToArray();

    private static AngleSharp.Dom.IElement FindLink(IRenderedComponent<CollectiblesPage> cut, string text) =>
        cut.FindAll("aside a.nav-link").Single(a => a.TextContent.Trim() == text);

    private static void ClickLink(IRenderedComponent<CollectiblesPage> cut, string text) => FindLink(cut, text).Click();
}
