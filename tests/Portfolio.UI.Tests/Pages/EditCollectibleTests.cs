using System.Reflection;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.UI.Pages;
using Portfolio.UI.Security;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class EditCollectibleTests : UiTestContext
{
    public EditCollectibleTests()
    {
        Portfolio.GetMintsAsync().Returns(new List<MintModel>
        {
            new() { Id = 1, Abbreviation = "P", Name = "Philadelphia" },
            new() { Id = 4, Abbreviation = "O", Name = "New Orleans" },
        });
        Portfolio.GetDenominationsAsync().Returns(new List<DenominationModel>
        {
            new() { Id = (int)CoinDenomination.Dollar, Description = "Dollar" },
        });
        Portfolio.GetGradingCompaniesAsync().Returns(new List<GradingCompanyModel>
        {
            new() { Id = 10, Abbreviation = "PCGS", Description = "Professional Coin Grading Service" },
        });
        Portfolio.GetCollectibleForEditAsync(42).Returns(_ => Morgan());
        Portfolio.UpdateCollectibleAsync(Arg.Any<UpdateCollectibleRequest>()).Returns(true);
    }

    private static UpdateCollectibleRequest Morgan()
    {
        var request = new UpdateCollectibleRequest
        {
            Id = 42,
            Year = "1888",
            Description = "1888-O Morgan Dollar",
            LongDescription = "<p>Original luster</p>",
            MintId = 4,
            DenominationId = (int)CoinDenomination.Dollar,
            GradingCompanyId = 10,
            Grade = "AU58",
            IsForSale = true,
            ListPrice = 80m,
        };
        request.PurchaseDetail.Quantity = 1;
        request.PurchaseDetail.Subtotal = 70m;
        request.PurchaseDetail.Shipping = 5m;
        request.PurchaseDetail.Tax = 2m;
        request.PurchaseDetail.Date = "2024-06-15";
        request.PurchaseDetail.SellerName = "Coin Shop";
        return request;
    }

    private IRenderedComponent<EditCollectible> RenderPage(int id = 42)
    {
        var cut = Render<EditCollectible>(p => p.Add(x => x.Id, id));
        cut.WaitForState(() => cut.FindAll("#editCollectibleForm, #editCollectibleMissing").Count > 0);
        return cut;
    }

    private NavigationManager Navigation => Services.GetRequiredService<NavigationManager>();

    [Fact]
    public void IsOwnerOnly_AtCollectibleEdit()
    {
        Assert.Equal(CollectibleAdmin.PolicyName, typeof(EditCollectible).GetCustomAttribute<AuthorizeAttribute>()?.Policy);
        Assert.Equal("/collectible/edit/{Id:int}", typeof(EditCollectible).GetCustomAttribute<RouteAttribute>()?.Template);
        Assert.Equal("/collectible/edit/42", EditCollectible.LinkFor(42));
        Assert.Equal("/collectible/1/42", EditCollectible.ItemLinkFor(42));
    }

    [Fact]
    public void FillsTheFormWithTheCoinsCurrentDetails()
    {
        var cut = RenderPage();

        Assert.Equal("1888-O Morgan Dollar", cut.Find("#description").GetAttribute("value"));
        Assert.Equal("1888", cut.Find("#year").GetAttribute("value"));
        Assert.Equal("AU58", cut.Find("#grade").GetAttribute("value"));
        Assert.Equal("4", cut.Find("#mint").GetAttribute("value"));
        Assert.Equal("10", cut.Find("#gradingCompany").GetAttribute("value"));
        Assert.Equal("2024-06-15", cut.Find("#purchaseDate").GetAttribute("value"));
        Assert.Equal("Coin Shop", cut.Find("#sellerName").GetAttribute("value"));
        Assert.Equal("<p>Original luster</p>", cut.Find("#longDescription").GetAttribute("value"));
        Assert.True(cut.Find("#isForSale").HasAttribute("checked"));
        Assert.Equal("80", cut.Find("#listPrice").GetAttribute("value"));
        Assert.Equal("Edit collectible", cut.Find("h1").TextContent);
    }

    [Fact]
    public void Save_UpdatesTheCoin_ThenReturnsToItsPage()
    {
        SignInAsAdmin();
        var cut = RenderPage();

        cut.Find("#description").Change("1888-O Morgan Dollar VAM-4");
        cut.Find("#grade").Change("MS62");
        cut.Find("#editCollectibleForm").Submit();

        cut.WaitForAssertion(() => Assert.EndsWith("/collectible/1/42", Navigation.Uri));
        Portfolio.Received(1).UpdateCollectibleAsync(Arg.Is<UpdateCollectibleRequest>(r =>
            r.Id == 42 &&
            r.Description == "1888-O Morgan Dollar VAM-4" &&
            r.Grade == "MS62" &&
            r.ListPrice == 80m &&
            r.PurchaseDetail.Total == 77m &&
            r.LongDescription == "<p>Original luster</p>"));
    }

    [Fact]
    public void Save_ClearsTheListPrice_WhenNoLongerForSale()
    {
        SignInAsAdmin();
        var cut = RenderPage();

        cut.Find("#isForSale").Change(false);
        Assert.Empty(cut.FindAll("#listPrice"));
        cut.Find("#editCollectibleForm").Submit();

        cut.WaitForAssertion(() => Portfolio.Received(1).UpdateCollectibleAsync(Arg.Is<UpdateCollectibleRequest>(r => !r.IsForSale && r.ListPrice == 0m)));
    }

    [Fact]
    public void Save_ShowsAnError_AndStays_WhenTheUpdateFails()
    {
        SignInAsAdmin();
        Portfolio.UpdateCollectibleAsync(Arg.Any<UpdateCollectibleRequest>()).Returns(false);
        var cut = RenderPage();
        var start = Navigation.Uri;

        cut.Find("#editCollectibleForm").Submit();

        cut.WaitForAssertion(() => Assert.Contains("couldn't be saved", cut.Find("#editCollectibleError").TextContent));
        Assert.Equal(start, Navigation.Uri);
    }

    [Fact]
    public void Save_IsRefused_ForUsersWhoAreNotTheOwner()
    {
        SignInAsSomeoneElse();
        var cut = RenderPage();

        cut.Find("#editCollectibleForm").Submit();

        cut.WaitForAssertion(() => Assert.Contains("signed in as the site owner", cut.Find("#editCollectibleError").TextContent));
        Portfolio.DidNotReceiveWithAnyArgs().UpdateCollectibleAsync(default!);
    }

    [Fact]
    public void Save_RequiresADescription()
    {
        SignInAsAdmin();
        var cut = RenderPage();

        cut.Find("#description").Change("");
        cut.Find("#editCollectibleForm").Submit();

        Assert.Contains("Description is required", cut.Markup);
        Portfolio.DidNotReceiveWithAnyArgs().UpdateCollectibleAsync(default!);
    }

    [Fact]
    public void Cancel_GoesBackToTheItemsPage()
    {
        Assert.Equal("/collectible/1/42", RenderPage().Find("#cancelEditLink").GetAttribute("href"));
    }

    [Fact]
    public void UnknownCoin_SaysItCouldNotBeFound()
    {
        Portfolio.GetCollectibleForEditAsync(7).Returns((UpdateCollectibleRequest?)null);

        var cut = RenderPage(7);

        Assert.NotNull(cut.Find("#editCollectibleMissing"));
        Assert.Empty(cut.FindAll("#editCollectibleForm"));
    }
}

public class ItemEditLinkTests : UiTestContext
{
    public ItemEditLinkTests()
    {
        Portfolio.GetCollectibleByIdAsync(5, CollectibleType.Coin).Returns(_ => new CollectibleModel { Id = 5, Description = "1921 Peace Dollar", Quantity = 1 });
    }

    private IRenderedComponent<Item> RenderItem()
    {
        var cut = Render<Item>(p => p.Add(x => x.Id, 5).Add(x => x.CollectibleType, (int)CollectibleType.Coin));
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("h1")));
        return cut;
    }

    [Fact]
    public void Visitors_DoNotSeeEdit()
    {
        Assert.Empty(RenderItem().FindAll("#editCollectibleLink"));
    }

    [Fact]
    public void SignedInNonOwners_DoNotSeeEdit()
    {
        SignInAsSomeoneElse();

        Assert.Empty(RenderItem().FindAll("#editCollectibleLink"));
    }

    [Fact]
    public void Owner_SeesEdit_LinkingToTheEditPage()
    {
        SignInAsAdmin();
        var cut = RenderItem();

        cut.WaitForAssertion(() => Assert.Equal("/collectible/edit/5", cut.Find("#editCollectibleLink").GetAttribute("href")));
        Assert.Contains("Edit collectible", cut.Find("#editCollectibleLink").TextContent);
    }
}
