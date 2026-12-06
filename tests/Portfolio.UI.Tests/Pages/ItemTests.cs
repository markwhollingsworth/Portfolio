using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.UI.Pages;
using Portfolio.UI.Services.Images;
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
    public void MissingCollectible_ShowsNotFound_InsteadOfEmptyDetails()
    {
        Portfolio.GetCollectibleByIdAsync(Arg.Any<int>(), Arg.Any<CollectibleType>()).Returns((CollectibleModel?)null);

        var cut = RenderItem();

        cut.WaitForAssertion(() => Assert.Equal("404 - Collectible Not Found", cut.Find("h1").TextContent));
        Assert.Empty(cut.FindAll(".product-thumb-info-list, #mainImage"));
        Portfolio.DidNotReceive().GetCollectibleImagesAsync(Arg.Any<int>());
    }

    [Fact]
    public void InitializesGallery_AfterRender()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());

        var cut = RenderItem();

        // Once, after the first render: JavaScript has no browser to run in during the server render.
        Eventually.True(() => JSInterop.Invocations.Count(i => i.Identifier == "initializeGallery") == 1);
        cut.Render();
        Thread.Sleep(300);
        Assert.Single(JSInterop.Invocations, i => i.Identifier == "initializeGallery");
    }

    [Fact]
    public void GalleryErrors_AreRetried_ThenSurfaced()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        JSInterop.SetupVoid("initializeGallery").SetException(new JSException("gallery not loaded"));

        var cut = RenderItem();

        // OnAfterRenderAsync tries three times, then rethrows.
        Assert.Throws<JSException>(() => cut.WaitForState(() => false, TimeSpan.FromSeconds(5)));
        Assert.Equal(3, JSInterop.Invocations.Count(i => i.Identifier == "initializeGallery"));
    }

    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46];

    [Theory]
    [InlineData(true, "QUANTITY AVAILABLE")]
    [InlineData(false, "IN STOCK")]
    public void StockLabel_DependsOnWhetherTheItemIsForSale(bool isForSale, string label)
    {
        var coin = Peace();
        coin.IsForSale = isForSale;
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(coin);

        var cut = RenderItem();

        cut.WaitForAssertion(() => Assert.Equal($"{label}: 3", cut.Find("ul.list li").TextContent.Trim()));
    }

    [Fact]
    public void WithoutPhotos_ShowsThePlaceholder()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        Portfolio.GetCollectibleImagesAsync(5).Returns(new List<string>());

        var cut = RenderItem();

        cut.WaitForAssertion(() => Assert.Equal("img/no-image.svg", cut.Find("#collectibleGallery img").GetAttribute("src")));
    }

    [Fact]
    public void ShowsTheFirstPhoto_AndThumbnailsSwitchIt()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        Portfolio.GetCollectibleImagesAsync(5).Returns(new List<string> { "https://example.test/front.jpg", "https://example.test/back.jpg" });

        var cut = RenderItem();

        cut.WaitForAssertion(() => Assert.Equal("https://example.test/front.jpg", cut.Find("#mainImage").GetAttribute("src")));
        Assert.Equal("https://example.test/front.jpg", cut.Find("#collectibleGallery a").GetAttribute("href"));

        cut.FindAll("#collectibleGallery button")[1].Click();

        Assert.Equal("https://example.test/back.jpg", cut.Find("#mainImage").GetAttribute("src"));
    }

    [Fact]
    public void AddPhotos_IsShownOnlyToTheOwner()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());

        var visitor = RenderItem();
        visitor.WaitForAssertion(() => Assert.NotNull(visitor.Find("h1")));
        Assert.Empty(visitor.FindAll("#addPhotos"));

        SignInAsAdmin();
        var owner = RenderItem();
        owner.WaitForAssertion(() => Assert.NotNull(owner.Find("#addPhotos")));
    }

    [Fact]
    public void UploadedPhotos_AreAddedToTheGallery()
    {
        SignInAsAdmin();
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        Portfolio.GetCollectibleImagesAsync(5).Returns(new List<string>());
        ImageUploader.UploadAsync(5, Arg.Any<IBrowserFile>(), Arg.Any<CancellationToken>())
            .Returns(new ImageUploadResult("front.jpg", "https://example.test/new.jpg", null));
        var cut = RenderItem();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#addPhotos")));

        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromBinary(Jpeg, "front.jpg", contentType: "image/jpeg"));

        cut.WaitForAssertion(() => Assert.Equal("https://example.test/new.jpg", cut.Find("#mainImage").GetAttribute("src")));
        ImageUploader.Received(1).UploadAsync(5, Arg.Is<IBrowserFile>(f => f.Name == "front.jpg"), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void FailedUploads_AreListed()
    {
        SignInAsAdmin();
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        ImageUploader.UploadAsync(5, Arg.Any<IBrowserFile>(), Arg.Any<CancellationToken>())
            .Returns(new ImageUploadResult("front.jpg", null, "The photo could not be saved to storage."));
        var cut = RenderItem();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#addPhotos")));

        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromBinary(Jpeg, "front.jpg", contentType: "image/jpeg"));

        cut.WaitForAssertion(() => Assert.Contains("front.jpg: The photo could not be saved to storage.", cut.Find("#addPhotos").TextContent));
        Assert.Equal("img/no-image.svg", cut.Find("#collectibleGallery img").GetAttribute("src"));
    }

    [Fact]
    public async Task UploadPhotos_RefusesUsersWhoAreNotTheOwner()
    {
        SignInAsSomeoneElse();
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        var cut = RenderItem();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("h1")));
        var file = Substitute.For<IBrowserFile>();

        await cut.InvokeAsync(() => cut.Instance.UploadPhotosAsync([file]));

        await ImageUploader.DidNotReceive().UploadAsync(Arg.Any<int>(), Arg.Any<IBrowserFile>(), Arg.Any<CancellationToken>());
    }

    private string CurrentUri => Services.GetRequiredService<NavigationManager>().Uri;

    [Fact]
    public void Delete_IsShownOnlyToTheOwner()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());

        var visitor = RenderItem();
        visitor.WaitForAssertion(() => Assert.NotNull(visitor.Find("h1")));
        Assert.Empty(visitor.FindAll("#deleteCollectible"));

        SignInAsSomeoneElse();
        var stranger = RenderItem();
        stranger.WaitForAssertion(() => Assert.NotNull(stranger.Find("h1")));
        Assert.Empty(stranger.FindAll("#deleteCollectible"));

        SignInAsAdmin();
        var owner = RenderItem();
        owner.WaitForAssertion(() => Assert.NotNull(owner.Find("#deleteButton")));
    }

    [Fact]
    public void Delete_IsNotShown_WhenTheCollectibleWasNotFound()
    {
        SignInAsAdmin();
        Portfolio.GetCollectibleByIdAsync(Arg.Any<int>(), Arg.Any<CollectibleType>()).Returns((CollectibleModel?)null);

        var cut = RenderItem();

        cut.WaitForAssertion(() => Assert.Equal("404 - Collectible Not Found", cut.Find("h1").TextContent));
        Assert.Empty(cut.FindAll("#deleteCollectible"));
    }

    [Fact]
    public void Delete_IsNotShown_ForTypesOtherThanCoins()
    {
        SignInAsAdmin();
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Currency).Returns(Peace());

        var cut = RenderItem(type: (int)CollectibleType.Currency);

        cut.WaitForAssertion(() => Assert.Equal("1921 Peace Dollar", cut.Find("h1").TextContent));
        Assert.Empty(cut.FindAll("#deleteCollectible"));
    }

    [Fact]
    public void Delete_AsksForConfirmation_AndCanBeCancelled()
    {
        SignInAsAdmin();
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        var cut = RenderItem();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#deleteButton")));
        // Let the page finish its delayed gallery setup first, so clicks don't race a background render (this test was flaky on busy runs).
        Eventually.True(() => JSInterop.Invocations.Any(i => i.Identifier == "initializeGallery"));

        cut.Find("#deleteButton").Click();

        cut.WaitForAssertion(() => Assert.Contains("This can't be undone", cut.Find("#deleteCollectible").TextContent));
        Assert.NotNull(cut.Find("#confirmDeleteButton"));
        Deleter.DidNotReceive().DeleteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());

        cut.Find("#cancelDeleteButton").Click();

        Assert.NotNull(cut.Find("#deleteButton"));
        Assert.Empty(cut.FindAll("#confirmDeleteButton"));
        Deleter.DidNotReceive().DeleteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void ConfirmingDelete_DeletesTheCollectible_AndReturnsToTheList()
    {
        SignInAsAdmin();
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        Deleter.DeleteAsync(5, Arg.Any<CancellationToken>()).Returns(true);
        var cut = RenderItem();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#deleteButton")));

        cut.Find("#deleteButton").Click();
        cut.WaitForElement("#confirmDeleteButton").Click();

        cut.WaitForAssertion(() => Assert.EndsWith("/collectibles", CurrentUri));
        Deleter.Received(1).DeleteAsync(5, Arg.Any<CancellationToken>());
    }

    [Fact]
    public void FailedDelete_ShowsAnError_AndStaysOnThePage()
    {
        SignInAsAdmin();
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        Deleter.DeleteAsync(5, Arg.Any<CancellationToken>()).Returns(false);
        var cut = RenderItem();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#deleteButton")));

        cut.Find("#deleteButton").Click();
        cut.WaitForElement("#confirmDeleteButton").Click();

        cut.WaitForAssertion(() => Assert.Contains("could not be deleted", cut.Find("#deleteCollectible").TextContent));
        Assert.DoesNotContain("/collectibles", CurrentUri);
        Assert.False(cut.Find("#confirmDeleteButton").HasAttribute("disabled"));
    }

    [Fact]
    public void DeleteErrors_AreShown_AndStayOnThePage()
    {
        SignInAsAdmin();
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        Deleter.DeleteAsync(5, Arg.Any<CancellationToken>()).Returns<bool>(_ => throw new InvalidOperationException("db down"));
        var cut = RenderItem();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#deleteButton")));

        cut.Find("#deleteButton").Click();
        cut.WaitForElement("#confirmDeleteButton").Click();

        cut.WaitForAssertion(() => Assert.Contains("could not be deleted", cut.Find("#deleteCollectible").TextContent));
        Assert.DoesNotContain("/collectibles", CurrentUri);
    }

    [Fact]
    public async Task DeleteCollectible_RefusesUsersWhoAreNotTheOwner()
    {
        SignInAsSomeoneElse();
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        var cut = RenderItem();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("h1")));

        await cut.InvokeAsync(() => cut.Instance.DeleteCollectibleAsync());

        await Deleter.DidNotReceive().DeleteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
        Assert.DoesNotContain("/collectibles", CurrentUri);
    }

    [Fact]
    public async Task DeleteCollectible_RefusesSignedOutVisitors()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(Peace());
        var cut = RenderItem();
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("h1")));

        await cut.InvokeAsync(() => cut.Instance.DeleteCollectibleAsync());

        await Deleter.DidNotReceive().DeleteAsync(Arg.Any<int>(), Arg.Any<CancellationToken>());
    }
}