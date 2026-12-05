using Microsoft.JSInterop;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.UI.Pages;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class ItemTests : UiTestContext
{
    private static CollectibleModel Peace() => new()
    {
        Id = 5,
        Description = "1921 Peace Dollar",
        LongDescription = "<p id='long'>High relief</p>",
        CollectibleType = CollectibleType.Coin,
        ListPrice = 99.95m,
        Quantity = 3,
        IsForSale = true,
        MintId = 1,
        DenominationId = 6,
        GradingCompanyId = 2,
    };

    private IRenderedComponent<Item> RenderItem(int id = 5, int type = 1) =>
        Render<Item>(p => p.Add(x => x.Id, id).Add(x => x.CollectibleType, type));

    [Fact]
    public void ShowsCollectibleDetails_WithLookups()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        Portfolio.GetMintByIdAsync(1).Returns(new MintModel { Id = 1, Name = "Philadelphia", Abbreviation = "P" });
        Portfolio.GetDenominationByIdAsync(6).Returns(new DenominationModel { Id = 6, Description = "Dollar" });
        Portfolio.GetGradingCompanyByIdAsync(2).Returns(new GradingCompanyModel { Id = 2, Description = "Professional Coin Grading Service", Abbreviation = "PCGS" });

        var cut = RenderItem();

        cut.WaitForAssertion(() => Assert.Equal("1921 Peace Dollar", cut.Find("h1").TextContent));
        Assert.Contains(99.95m.ToString("C2"), cut.Markup);
        Assert.Equal("3", cut.Find("li strong").TextContent);
        Assert.Equal("High relief", cut.Find("#long").TextContent);
        Assert.Contains("Philadelphia (P)", cut.Markup);
        Assert.Contains("Dollar", cut.Markup);
        Assert.Contains("Professional Coin Grading Service (PCGS)", cut.Markup);
        Assert.Contains("Add to cart", cut.Markup);
    }

    [Fact]
    public void ItemNotForSale_DisablesCart()
    {
        var coin = Peace();
        coin.IsForSale = false;
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(coin);

        var cut = RenderItem();

        cut.WaitForAssertion(() => Assert.Contains("Not For Sale", cut.Markup));
        Assert.All(cut.FindAll("input.qty, input.minus, input.plus"), i => Assert.True(i.HasAttribute("disabled")));
    }

    [Fact]
    public void SkipsLookups_WhenIdsAreMissing()
    {
        var coin = Peace();
        coin.MintId = coin.DenominationId = coin.GradingCompanyId = null;
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(coin);

        var cut = RenderItem();

        cut.WaitForAssertion(() => Assert.Equal("1921 Peace Dollar", cut.Find("h1").TextContent));
        Portfolio.DidNotReceive().GetMintByIdAsync(Arg.Any<int>());
        Portfolio.DidNotReceive().GetDenominationByIdAsync(Arg.Any<int>());
        Portfolio.DidNotReceive().GetGradingCompanyByIdAsync(Arg.Any<int>());
        Assert.DoesNotContain("PCGS", cut.Markup);
    }

    [Theory]
    [InlineData(0, "Other")]
    [InlineData(1, "Coin")]
    [InlineData(2, "Currency")]
    [InlineData(42, "Other")]
    public void Breadcrumb_ShowsCollectibleType(int type, string expected)
    {
        Portfolio.GetCollectibleByIdAsync(5, (CollectibleType)type).Returns(Peace());

        var cut = RenderItem(type: type);

        cut.WaitForAssertion(() => Assert.Contains(cut.FindAll(".breadcrumb li"), li => li.TextContent.Trim() == expected));
    }

    [Fact]
    public void MissingCollectible_RendersEmptyDetails()
    {
        Portfolio.GetCollectibleByIdAsync(Arg.Any<int>(), Arg.Any<CollectibleType>()).Returns((CollectibleModel?)null);

        var cut = RenderItem();

        cut.WaitForAssertion(() => Assert.Equal("", cut.Find("h1").TextContent));
    }

    [Fact]
    public void ServiceFailure_RendersEmptyDetails()
    {
        Portfolio.GetCollectibleByIdAsync(Arg.Any<int>(), Arg.Any<CollectibleType>())
            .Returns<CollectibleModel?>(_ => throw new InvalidOperationException("db down"));

        var cut = RenderItem();

        cut.WaitForAssertion(() => Assert.Equal("", cut.Find("h1").TextContent));
    }

    [Fact]
    public void InitializesGallery_AfterRender()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());

        var cut = RenderItem();

        Eventually.True(() => JSInterop.Invocations.Count(i => i.Identifier == "initializeGallery") >= 2);
    }

    [Fact]
    public void GalleryErrors_AreRetried_ThenSurfaced()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        JSInterop.SetupVoid("initializeGallery").SetException(new JSException("gallery not loaded"));

        var cut = RenderItem();

        // OnParametersSetAsync swallows its failure; OnAfterRenderAsync retries three times, then rethrows.
        Assert.Throws<JSException>(() => cut.WaitForState(() => false, TimeSpan.FromSeconds(5)));
        Assert.Equal(4, JSInterop.Invocations.Count(i => i.Identifier == "initializeGallery"));
    }
}
