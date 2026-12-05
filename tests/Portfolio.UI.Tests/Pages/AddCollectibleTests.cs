using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Portfolio.Shared.Enums;
using Portfolio.Shared.Helpers;
using Portfolio.Shared.Models;
using Portfolio.Shared.Models.Collectibles;
using Portfolio.Shared.Requests.Collectibles;
using Portfolio.UI.Pages;
using Portfolio.UI.Security;
using Portfolio.UI.Services.Images;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class AddCollectibleTests : UiTestContext
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46];

    public AddCollectibleTests()
    {
        Portfolio.GetMintsAsync().Returns(new List<MintModel>
        {
            new() { Id = 1, Abbreviation = "P", Name = "Philadelphia" },
            new() { Id = 3, Abbreviation = "S", Name = "San Francisco" },
        });
        Portfolio.GetDenominationsAsync().Returns(new List<DenominationModel>
        {
            new() { Id = (int)CoinDenomination.Cent, Description = "Cent" },
            new() { Id = (int)CoinDenomination.Dollar, Description = "Dollar" },
        });
        Portfolio.GetGradingCompaniesAsync().Returns(new List<GradingCompanyModel>
        {
            new() { Id = 10, Abbreviation = "PCGS", Description = "Professional Coin Grading Service" },
            new() { Id = 11, Abbreviation = "NGC", Description = "Numismatic Guaranty Company" },
        });
        Portfolio.GetAllCollectiblesAsync().Returns(new List<CollectibleModel>());
        Portfolio.AddCollectibleAsync(Arg.Any<AddCollectibleRequest>()).Returns(42);
    }

    private IRenderedComponent<AddCollectible> RenderPage()
    {
        var cut = Render<AddCollectible>();
        cut.WaitForState(() => cut.FindAll("#addCollectibleForm").Count > 0);
        return cut;
    }

    private static void FillRequired(IRenderedComponent<AddCollectible> cut, string description = "1921-P Morgan Dollar MS63 PCGS")
    {
        cut.Find("#description").Change(description);
    }

    [Fact]
    public void Page_RequiresTheCollectibleAdminPolicy()
    {
        var attribute = typeof(AddCollectible).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(attribute);
        Assert.Equal(CollectibleAdmin.PolicyName, attribute.Policy);
    }

    [Fact]
    public void FillsTheDropdowns_FromTheLookups()
    {
        var cut = RenderPage();

        Assert.Equal(["—", "Philadelphia (P)", "San Francisco (S)"], cut.FindAll("#mint option").Select(o => o.TextContent));
        Assert.Equal(["—", "Cent", "Dollar"], cut.FindAll("#denomination option").Select(o => o.TextContent));
        Assert.Equal(["—", "NGC", "PCGS"], cut.FindAll("#gradingCompany option").Select(o => o.TextContent));
    }

    [Fact]
    public void ValidSubmit_SavesAsNotForSale_WithTotalAndFreePrice()
    {
        SignInAsAdmin();
        var cut = RenderPage();
        FillRequired(cut);
        cut.Find("#year").Change("1921");
        cut.Find("#mint").Change("1");
        cut.Find("#subtotal").Change("40");
        cut.Find("#shipping").Change("4.5");
        cut.Find("#tax").Change("1.25");

        cut.Find("#addCollectibleForm").Submit();

        Portfolio.Received(1).AddCollectibleAsync(Arg.Is<AddCollectibleRequest>(r =>
            r.Description == "1921-P Morgan Dollar MS63 PCGS" &&
            r.Year == "1921" &&
            r.MintId == 1 &&
            !r.IsForSale &&
            r.ListPrice == 0M &&
            r.PurchaseDetail.Total == 45.75M));
        cut.WaitForAssertion(() => Assert.Contains("Added \"1921-P Morgan Dollar MS63 PCGS\".", cut.Find("#saveOutcome").TextContent));
        Assert.Equal("/collectible/1/42", cut.Find("#saveOutcome a").GetAttribute("href"));
    }

    [Fact]
    public void AfterSaving_TheFormIsCleared()
    {
        SignInAsAdmin();
        var cut = RenderPage();
        FillRequired(cut);

        cut.Find("#addCollectibleForm").Submit();

        cut.WaitForAssertion(() => Assert.Equal(string.Empty, cut.Find("#description").GetAttribute("value")));
        Assert.Equal(DateTime.Today.ToString("yyyy-MM-dd"), cut.Find("#purchaseDate").GetAttribute("value"));
    }

    [Fact]
    public void ForSale_ShowsListPrice_AndSavesIt()
    {
        SignInAsAdmin();
        var cut = RenderPage();
        Assert.Empty(cut.FindAll("#listPrice"));

        FillRequired(cut);
        cut.Find("#isForSale").Change(true);
        cut.Find("#listPrice").Change("75");
        cut.Find("#addCollectibleForm").Submit();

        Portfolio.Received(1).AddCollectibleAsync(Arg.Is<AddCollectibleRequest>(r => r.IsForSale && r.ListPrice == 75M));
    }

    [Fact]
    public void InvalidSubmit_DoesNotSave()
    {
        SignInAsAdmin();
        var cut = RenderPage();

        cut.Find("#addCollectibleForm").Submit();

        Portfolio.DidNotReceive().AddCollectibleAsync(Arg.Any<AddCollectibleRequest>());
        Assert.Contains("Description is required", cut.Markup);
    }

    [Fact]
    public void RefusesToSave_WhenNotSignedInAsTheOwner()
    {
        SignInAsSomeoneElse();
        var cut = RenderPage();
        FillRequired(cut);

        cut.Find("#addCollectibleForm").Submit();

        Portfolio.DidNotReceive().AddCollectibleAsync(Arg.Any<AddCollectibleRequest>());
        Assert.Contains("signed in as the site owner", cut.Find("#saveOutcome").TextContent);
    }

    [Fact]
    public void SaveFailure_ShowsAnError_AndKeepsTheForm()
    {
        SignInAsAdmin();
        Portfolio.AddCollectibleAsync(Arg.Any<AddCollectibleRequest>()).Returns(0);
        var cut = RenderPage();
        FillRequired(cut);

        cut.Find("#addCollectibleForm").Submit();

        cut.WaitForAssertion(() => Assert.Contains("could not be saved", cut.Find("#saveOutcome").TextContent));
        Assert.Equal("1921-P Morgan Dollar MS63 PCGS", cut.Find("#description").GetAttribute("value"));
    }

    [Fact]
    public void ChosenPhotos_AreUploaded_ForTheNewCollectible()
    {
        SignInAsAdmin();
        ImageUploader.UploadAsync(42, Arg.Any<IBrowserFile>(), Arg.Any<CancellationToken>())
            .Returns(c => new ImageUploadResult(c.Arg<IBrowserFile>().Name, "https://example.test/x.jpg", null));
        var cut = RenderPage();
        FillRequired(cut);

        cut.FindComponent<InputFile>().UploadFiles(
            InputFileContent.CreateFromBinary(Jpeg, "front.jpg", contentType: "image/jpeg"),
            InputFileContent.CreateFromBinary(Jpeg, "back.jpg", contentType: "image/jpeg"));
        cut.Find("#addCollectibleForm").Submit();

        cut.WaitForAssertion(() => Assert.Contains("with 2 photos", cut.Find("#saveOutcome").TextContent));
        ImageUploader.Received(2).UploadAsync(42, Arg.Any<IBrowserFile>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void PhotoFailures_AreListed_ButTheCollectibleIsStillSaved()
    {
        SignInAsAdmin();
        ImageUploader.UploadAsync(42, Arg.Any<IBrowserFile>(), Arg.Any<CancellationToken>())
            .Returns(new ImageUploadResult("front.jpg", null, "The photo could not be saved to storage."));
        var cut = RenderPage();
        FillRequired(cut);

        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromBinary(Jpeg, "front.jpg", contentType: "image/jpeg"));
        cut.Find("#addCollectibleForm").Submit();

        cut.WaitForAssertion(() => Assert.Contains("1 of 1 photos could not be uploaded", cut.Find("#saveOutcome").TextContent));
        Assert.Contains("front.jpg: The photo could not be saved to storage.", cut.Find("#saveOutcome").TextContent);
    }

    [Fact]
    public void PhotoPicker_RejectsUnsupportedFiles_AndDoesNotUploadThem()
    {
        SignInAsAdmin();
        var cut = RenderPage();
        FillRequired(cut);

        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("not a photo", "notes.txt", contentType: "text/plain"));
        Assert.Contains("notes.txt: Only JPEG, PNG and WebP photos can be uploaded.", cut.Markup);

        cut.Find("#addCollectibleForm").Submit();

        cut.WaitForAssertion(() => Assert.Contains("Added", cut.Find("#saveOutcome").TextContent));
        ImageUploader.DidNotReceive().UploadAsync(Arg.Any<int>(), Arg.Any<IBrowserFile>(), Arg.Any<CancellationToken>());
    }

    private IRenderedComponent<AddCollectible> OpenBulkTab(string text)
    {
        var cut = RenderPage();
        cut.FindAll("button[role=tab]").Single(b => b.TextContent.Contains("Bulk import")).Click();
        cut.Find("#bulkText").Input(text);
        cut.Find("#previewButton").Click();
        return cut;
    }

    [Fact]
    public void BulkPreview_ShowsWhatEachLineWillSave()
    {
        var cut = OpenBulkTab("2 - 2024-S Morgan Dollar w/packaging/coa\n1 - 1960-P Penny MS65 RD PCGS");

        cut.WaitForAssertion(() => Assert.Contains("2 ready to save", cut.Find("#previewSummary").TextContent));
        var rows = cut.FindAll("#previewTable tbody tr");
        Assert.Equal(2, rows.Count);
        Assert.Equal(["2", "2024-S Morgan Dollar w/packaging/coa", "2024", "S", "Dollar", "—", "—"],
            rows[0].QuerySelectorAll("td").Skip(1).Select(td => td.TextContent.Trim()));
        Assert.Equal(["1", "1960-P Penny MS65 RD PCGS", "1960", "P", "Cent", "PCGS", "MS65 RD"],
            rows[1].QuerySelectorAll("td").Skip(1).Select(td => td.TextContent.Trim()));
        Assert.Equal(2, cut.FindAll("#previewCards .card").Count);
    }

    [Fact]
    public void BulkPreview_UnticksItemsAlreadyInInventory_AndFlagsUnreadableLines()
    {
        Portfolio.GetAllCollectiblesAsync().Returns(new List<CollectibleModel> { new() { Id = 7, Description = "2021-P Peace Dollar w/packaging/coa" } });

        var cut = OpenBulkTab("3 - 2021-P Peace Dollar w/packaging/coa\nPeace dollar with no quantity\n1 - 2024-P Peace Dollar w/packaging/coa");

        cut.WaitForAssertion(() => Assert.Contains("1 ready to save", cut.Find("#previewSummary").TextContent));
        Assert.Contains("1 already in inventory", cut.Find("#previewSummary").TextContent);
        Assert.Contains("1 couldn't be read", cut.Find("#previewSummary").TextContent);
        var boxes = cut.FindAll("#previewTable tbody input[type=checkbox]");
        Assert.False(boxes[0].HasAttribute("checked"));
        Assert.True(boxes[1].HasAttribute("disabled"));
    }

    [Fact]
    public void BulkSave_SavesTickedLines_AsNotForSale_AndRemovesThemFromThePreview()
    {
        SignInAsAdmin();
        var cut = OpenBulkTab("2 - 2024-S Morgan Dollar w/packaging/coa\n1 - 1922-P Peace Dollar NGC MS64");

        cut.Find("#saveBulkButton").Click();

        cut.WaitForAssertion(() => Assert.Contains("Saved 2 items.", cut.Find("#bulkOutcome").TextContent));
        Portfolio.Received(1).AddCollectibleAsync(Arg.Is<AddCollectibleRequest>(r =>
            r.Description == "2024-S Morgan Dollar w/packaging/coa" && r.PurchaseDetail.Quantity == 2 && r.MintId == 3 && !r.IsForSale));
        Portfolio.Received(1).AddCollectibleAsync(Arg.Is<AddCollectibleRequest>(r =>
            r.Description == "1922-P Peace Dollar NGC MS64" && r.Grade == "MS64" && !r.IsForSale));
        Assert.Empty(cut.FindAll("#previewTable tbody tr"));
    }

    [Fact]
    public void BulkSave_UntickedLinesAreSkipped()
    {
        SignInAsAdmin();
        var cut = OpenBulkTab("1 - 2024-P Morgan Dollar\n1 - 2025-P Morgan Dollar");

        cut.FindAll("#previewTable tbody input[type=checkbox]")[0].Change(false);
        cut.Find("#saveBulkButton").Click();

        cut.WaitForAssertion(() => Assert.Contains("Saved 1 item.", cut.Find("#bulkOutcome").TextContent));
        Portfolio.Received(1).AddCollectibleAsync(Arg.Any<AddCollectibleRequest>());
        Portfolio.Received(1).AddCollectibleAsync(Arg.Is<AddCollectibleRequest>(r => r.Description == "2025-P Morgan Dollar"));
    }

    [Fact]
    public void BulkSave_CanMarkItemsForSale()
    {
        SignInAsAdmin();
        var cut = OpenBulkTab("1 - 2024-P Morgan Dollar");

        cut.Find("#bulkForSale").Change(true);
        cut.Find("#saveBulkButton").Click();

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("#bulkOutcome")));
        Portfolio.Received(1).AddCollectibleAsync(Arg.Is<AddCollectibleRequest>(r => r.IsForSale));
    }

    [Fact]
    public void BulkSave_KeepsFailedLines_SoTheyCanBeRetried()
    {
        SignInAsAdmin();
        Portfolio.AddCollectibleAsync(Arg.Is<AddCollectibleRequest>(r => r.Description.StartsWith("2025"))).Returns(0);
        var cut = OpenBulkTab("1 - 2024-P Morgan Dollar\n1 - 2025-P Morgan Dollar");

        cut.Find("#saveBulkButton").Click();

        cut.WaitForAssertion(() => Assert.Contains("1 could not be saved", cut.Find("#bulkOutcome").TextContent));
        Assert.Contains("Line 2: 2025-P Morgan Dollar", cut.Find("#bulkOutcome").TextContent);
        var remaining = Assert.Single(cut.FindAll("#previewTable tbody tr"));
        Assert.Contains("2025-P Morgan Dollar", remaining.TextContent);
        Assert.Equal("Save 1 item", cut.Find("#saveBulkButton").TextContent.Trim());
    }

    [Fact]
    public void BulkSave_RefusesToSave_WhenNotSignedInAsTheOwner()
    {
        var cut = OpenBulkTab("1 - 2024-P Morgan Dollar");

        cut.Find("#saveBulkButton").Click();

        Portfolio.DidNotReceive().AddCollectibleAsync(Arg.Any<AddCollectibleRequest>());
        Assert.Contains("signed in as the site owner", cut.Find("#bulkOutcome").TextContent);
    }

    [Fact]
    public void ToRequest_CopiesTheParsedLine_WithNoPriceOrPurchaseDate()
    {
        var line = new ParsedInventoryLine(1, "2 - 1922-P Peace Dollar NGC MS64", 2, "1922-P Peace Dollar NGC MS64", "1922", 1, 6, 11, "MS64", null);

        var request = AddCollectible.ToRequest(line, isForSale: false);

        Assert.Equal("1922-P Peace Dollar NGC MS64", request.Description);
        Assert.Equal("1922", request.Year);
        Assert.Equal(1, request.MintId);
        Assert.Equal(6, request.DenominationId);
        Assert.Equal(11, request.GradingCompanyId);
        Assert.Equal("MS64", request.Grade);
        Assert.False(request.IsForSale);
        Assert.Equal(0M, request.ListPrice);
        Assert.Equal(2, request.PurchaseDetail.Quantity);
        Assert.Equal(string.Empty, request.PurchaseDetail.Date);
    }
}
