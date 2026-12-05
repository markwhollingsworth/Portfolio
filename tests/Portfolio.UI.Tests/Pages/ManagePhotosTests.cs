using Bunit.TestDoubles;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.UI.Models;
using Portfolio.UI.Pages;
using Portfolio.UI.Security;
using Portfolio.UI.Services.Photos;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class ManagePhotosTests : UiTestContext
{
    private readonly IPhotoAdminService _admin = Substitute.For<IPhotoAdminService>();

    public ManagePhotosTests()
    {
        Services.AddSingleton(_admin);
        _admin.GetAllAsync(default).ReturnsForAnyArgs(Array.Empty<PhotoModel>());
    }

    private static PhotoModel Photo(string id, bool published = false, string title = "") => new()
    {
        Id = id,
        File = $"https://x.test/photos/{id}.jpg",
        Thumbnail = $"https://x.test/thumbs/{id}.jpg",
        Title = title,
        Location = "West Hartford, CT",
        DateTaken = new DateOnly(2026, 9, 5),
        Tags = ["Lake", "Connecticut"],
        Description = "Morning",
        Published = published,
    };

    private void HasPhotos(params PhotoModel[] photos) => _admin.GetAllAsync(default).ReturnsForAnyArgs(photos);

    private static AngleSharp.Dom.IElement Item(IRenderedComponent<ManagePhotos> cut, string id) =>
        cut.Find($".photo-admin-item[data-photo-id='{id}']");

    [Fact]
    public void IsOwnerOnly()
    {
        var attribute = typeof(ManagePhotos).GetCustomAttribute<AuthorizeAttribute>();

        Assert.Equal(CollectibleAdmin.PolicyName, attribute?.Policy);
        Assert.Equal("/photography/manage", typeof(ManagePhotos).GetCustomAttribute<RouteAttribute>()?.Template);
    }

    [Fact]
    public void WithNoPhotos_SaysSo()
    {
        Assert.NotNull(Render<ManagePhotos>().Find(".photo-admin-empty"));
    }

    [Fact]
    public void ShowsALoadError_WhenStorageFails()
    {
        _admin.GetAllAsync(default).ReturnsForAnyArgs<IReadOnlyList<PhotoModel>>(_ => throw new IOException());

        Assert.Contains("couldn't be loaded", Render<ManagePhotos>().Find(".alert-danger").TextContent);
    }

    [Fact]
    public void ListsEachPhoto_WithItsDetailsAndStatus()
    {
        HasPhotos(Photo("draft"), Photo("live", published: true, title: "Still water"));

        var cut = Render<ManagePhotos>();

        var draft = Item(cut, "draft");
        Assert.Equal("Draft", draft.QuerySelector(".photo-admin-status")!.TextContent.Trim());
        Assert.Equal("https://x.test/thumbs/draft.jpg", draft.QuerySelector("img")!.GetAttribute("src"));
        Assert.Equal("Untitled photo", draft.QuerySelector("img")!.GetAttribute("alt"));
        Assert.Equal("West Hartford, CT", draft.QuerySelector(".photo-admin-location")!.GetAttribute("value"));
        Assert.Equal("2026-09-05", draft.QuerySelector(".photo-admin-date")!.GetAttribute("value"));
        Assert.Equal("Lake, Connecticut", draft.QuerySelector(".photo-admin-tags")!.GetAttribute("value"));

        var live = Item(cut, "live");
        Assert.Equal("Published", live.QuerySelector(".photo-admin-status")!.TextContent.Trim());
        Assert.Equal("Still water", live.QuerySelector(".photo-admin-title")!.GetAttribute("value"));
        Assert.True(live.QuerySelector(".photo-admin-published")!.HasAttribute("checked"));
    }

    [Fact]
    public void Save_SendsTheEditedDetails_AndShowsTheNewStatus()
    {
        HasPhotos(Photo("a"));
        _admin.UpdateAsync(default!, default!).ReturnsForAnyArgs(call =>
        {
            var d = call.Arg<PhotoDetails>();
            return Photo("a") with { Title = d.Title, Tags = d.Tags, Published = d.Published };
        });
        var cut = Render<ManagePhotos>();

        Item(cut, "a").QuerySelector(".photo-admin-title")!.Change("Still water");
        cut.Find(".photo-admin-tags").Change("Lake,  Reflection , ");
        cut.Find(".photo-admin-date").Change("2026-09-06");
        cut.Find(".photo-admin-published").Change(true);
        cut.Find(".photo-admin-save").Click();

        _admin.Received(1).UpdateAsync("a", Arg.Is<PhotoDetails>(d =>
            d.Title == "Still water" &&
            d.Tags.SequenceEqual(new[] { "Lake", "Reflection" }) &&
            d.DateTaken == new DateOnly(2026, 9, 6) &&
            d.Location == "West Hartford, CT" &&
            d.Description == "Morning" &&
            d.Published), Arg.Any<CancellationToken>());
        Assert.Equal("Saved. It's in the gallery.", cut.Find(".photo-admin-message").TextContent);
        Assert.Equal("Published", cut.Find(".photo-admin-status").TextContent.Trim());
    }

    [Fact]
    public void Save_AsDraft_SaysSo()
    {
        HasPhotos(Photo("a"));
        _admin.UpdateAsync(default!, default!).ReturnsForAnyArgs(Photo("a"));
        var cut = Render<ManagePhotos>();

        cut.Find(".photo-admin-save").Click();

        Assert.Equal("Saved as a draft.", cut.Find(".photo-admin-message").TextContent);
    }

    [Fact]
    public void Publishing_WithoutATitle_IsRefused()
    {
        HasPhotos(Photo("a"));
        var cut = Render<ManagePhotos>();

        cut.Find(".photo-admin-published").Change(true);
        cut.Find(".photo-admin-save").Click();

        Assert.Equal("Add a title before publishing.", cut.Find(".photo-admin-message").TextContent);
        _admin.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default!);
    }

    [Fact]
    public void Save_ReportsFailures()
    {
        HasPhotos(Photo("a"), Photo("b"));
        _admin.UpdateAsync("a", Arg.Any<PhotoDetails>(), Arg.Any<CancellationToken>()).Returns<PhotoModel?>(_ => throw new PhotoCatalogConflictException());
        _admin.UpdateAsync("b", Arg.Any<PhotoDetails>(), Arg.Any<CancellationToken>()).Returns((PhotoModel?)null);
        var cut = Render<ManagePhotos>();

        Item(cut, "a").QuerySelector(".photo-admin-save")!.Click();
        Item(cut, "b").QuerySelector(".photo-admin-save")!.Click();

        Assert.Equal("The changes couldn't be saved. Try again.", Item(cut, "a").QuerySelector(".photo-admin-message")!.TextContent);
        Assert.Equal("This photo no longer exists. Refresh the page.", Item(cut, "b").QuerySelector(".photo-admin-message")!.TextContent);
    }

    [Fact]
    public void Delete_AsksForConfirmation_ThenRemovesThePhoto()
    {
        HasPhotos(Photo("a"), Photo("b"));
        var cut = Render<ManagePhotos>();

        Item(cut, "a").QuerySelector(".photo-admin-delete")!.Click();
        _admin.DidNotReceiveWithAnyArgs().DeleteAsync(default!);

        Item(cut, "a").QuerySelector(".photo-admin-confirm-delete")!.Click();

        _admin.Received(1).DeleteAsync("a", Arg.Any<CancellationToken>());
        Assert.Single(cut.FindAll(".photo-admin-item"));
    }

    [Fact]
    public void Delete_CanBeCancelled()
    {
        HasPhotos(Photo("a"));
        var cut = Render<ManagePhotos>();

        cut.Find(".photo-admin-delete").Click();
        cut.Find(".photo-admin-cancel-delete").Click();

        Assert.Empty(cut.FindAll(".photo-admin-confirm-delete"));
        _admin.DidNotReceiveWithAnyArgs().DeleteAsync(default!);
    }

    [Fact]
    public void Delete_ReportsFailures_AndKeepsThePhoto()
    {
        HasPhotos(Photo("a"));
        _admin.DeleteAsync("a", Arg.Any<CancellationToken>()).Returns<bool>(_ => throw new IOException());
        var cut = Render<ManagePhotos>();

        cut.Find(".photo-admin-delete").Click();
        cut.Find(".photo-admin-confirm-delete").Click();

        Assert.Single(cut.FindAll(".photo-admin-item"));
        Assert.Equal("The photo couldn't be deleted. Try again.", cut.Find(".photo-admin-message").TextContent);
    }

    [Fact]
    public void UploadButton_IsDisabled_UntilPhotosAreChosen()
    {
        Assert.True(Render<ManagePhotos>().Find(".photo-admin-upload-button").HasAttribute("disabled"));
    }

    [Fact]
    public void Upload_AddsEachPhoto_AsADraftAtTheTop_AndListsFailures()
    {
        HasPhotos(Photo("existing", published: true, title: "Old"));
        _admin.AddAsync("one.jpeg", "image/jpeg", Arg.Any<long>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(new PhotoUploadResult("one.jpeg", Photo("new1"), null));
        _admin.AddAsync("two.jpeg", "image/jpeg", Arg.Any<long>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(new PhotoUploadResult("two.jpeg", null, "The file isn't a photo that can be read."));
        var cut = Render<ManagePhotos>();

        cut.FindComponent<InputFile>().UploadFiles(
            InputFileContent.CreateFromBinary(TestImages.Jpeg(), "one.jpeg", contentType: "image/jpeg"),
            InputFileContent.CreateFromBinary(TestImages.BrokenJpeg(), "two.jpeg", contentType: "image/jpeg"));
        cut.Find(".photo-admin-upload-button").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Equal(["new1", "existing"], cut.FindAll(".photo-admin-item").Select(i => i.GetAttribute("data-photo-id")));
            Assert.Equal("two.jpeg: The file isn't a photo that can be read.", cut.Find(".photo-admin-upload-errors li").TextContent.Trim());
        });
        Assert.True(cut.Find(".photo-admin-upload-button").HasAttribute("disabled"));
    }
}

public class FooterAdminLinkTests : BunitContext
{
    private readonly BunitAuthorizationContext _auth;

    public FooterAdminLinkTests()
    {
        _auth = AddAuthorization();
    }

    private IRenderedComponent<MainLayout> RenderLayout() =>
        Render<MainLayout>(p => p.Add(x => x.Body, (RenderFragment)(b => b.AddMarkupContent(0, "<p>page</p>"))));

    [Fact]
    public void OwnerSees_ManagePhotos()
    {
        _auth.SetAuthorized("Owner");
        _auth.SetPolicies(CollectibleAdmin.PolicyName);

        var link = RenderLayout().FindAll("#footerAccount a").SingleOrDefault(a => a.TextContent == "Manage photos");

        Assert.Equal("/photography/manage", link?.GetAttribute("href"));
    }

    [Fact]
    public void OtherVisitors_DontSeeManagePhotos()
    {
        Assert.DoesNotContain("Manage photos", RenderLayout().Find("#footerAccount").TextContent);

        _auth.SetAuthorized("Someone");
        Assert.DoesNotContain("Manage photos", RenderLayout().Find("#footerAccount").TextContent);
    }
}
