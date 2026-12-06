using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.UI.Models;
using Portfolio.UI.Pages;
using Portfolio.UI.Security;
using Portfolio.UI.Services;
using Portfolio.UI.Services.Photos;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class EditPhotoTests : UiTestContext
{
    private readonly IPhotoAdminService _admin = Substitute.For<IPhotoAdminService>();

    public EditPhotoTests() => Services.AddSingleton(_admin);

    private static PhotoModel Photo(string id, bool published = true) => new()
    {
        Id = id,
        File = $"https://x.test/photos/{id}.jpg",
        Thumbnail = $"https://x.test/thumbs/{id}.jpg",
        Title = "Lake",
        Location = "West Hartford, CT",
        DateTaken = new DateOnly(2026, 9, 5),
        Tags = ["Lake"],
        Published = published,
    };

    private IRenderedComponent<EditPhoto> RenderFor(string id) => Render<EditPhoto>(p => p.Add(x => x.Id, id));

    [Fact]
    public void IsOwnerOnly_AtPhotographyEdit()
    {
        Assert.Equal(CollectibleAdmin.PolicyName, typeof(EditPhoto).GetCustomAttribute<AuthorizeAttribute>()?.Policy);
        Assert.Equal("/photography/edit/{Id}", typeof(EditPhoto).GetCustomAttribute<RouteAttribute>()?.Template);
    }

    [Theory]
    [InlineData("abc123", "/photography/edit/abc123")]
    [InlineData("a b/c", "/photography/edit/a%20b%2Fc")]
    public void LinkFor_EscapesTheId(string id, string expected)
    {
        Assert.Equal(expected, EditPhoto.LinkFor(id));
    }

    [Fact]
    public void ShowsTheEditorForThatPhoto_DraftsIncluded()
    {
        _admin.GetAsync("a", Arg.Any<CancellationToken>()).Returns(Photo("a", published: false));

        var cut = RenderFor("a");

        var item = cut.Find(".photo-admin-item");
        Assert.Equal("a", item.GetAttribute("data-photo-id"));
        Assert.Equal("Lake", cut.Find(".photo-admin-title").GetAttribute("value"));
        Assert.Equal("Draft", cut.Find(".photo-admin-status").TextContent.Trim());
        Assert.Equal("Edit photo", cut.Find("h1").TextContent);
    }

    [Fact]
    public void Save_UpdatesThePhoto()
    {
        _admin.GetAsync("a", Arg.Any<CancellationToken>()).Returns(Photo("a"));
        _admin.UpdateAsync("a", Arg.Any<PhotoDetails>(), Arg.Any<CancellationToken>()).Returns(Photo("a") with { Title = "Pond" });
        var cut = RenderFor("a");

        cut.Find(".photo-admin-title").Change("Pond");
        cut.Find(".photo-admin-save").Click();

        _admin.Received(1).UpdateAsync("a", Arg.Is<PhotoDetails>(d => d.Title == "Pond" && d.Published), Arg.Any<CancellationToken>());
        Assert.Equal("Saved. It's in the gallery.", cut.Find(".photo-admin-message").TextContent);
    }

    [Fact]
    public void Delete_RemovesTheEditor_AndSaysSo()
    {
        _admin.GetAsync("a", Arg.Any<CancellationToken>()).Returns(Photo("a"));
        _admin.DeleteAsync("a", Arg.Any<CancellationToken>()).Returns(true);
        var cut = RenderFor("a");

        cut.Find(".photo-admin-delete").Click();
        cut.Find(".photo-admin-confirm-delete").Click();

        _admin.Received(1).DeleteAsync("a", Arg.Any<CancellationToken>());
        Assert.Empty(cut.FindAll(".photo-admin-item"));
        Assert.NotNull(cut.Find(".edit-photo-deleted"));
    }

    [Fact]
    public void UnknownPhoto_SaysItDoesNotExist()
    {
        _admin.GetAsync("gone", Arg.Any<CancellationToken>()).Returns((PhotoModel?)null);

        var cut = RenderFor("gone");

        Assert.NotNull(cut.Find(".edit-photo-missing"));
        Assert.Empty(cut.FindAll(".photo-admin-item"));
    }

    [Fact]
    public void LoadFailure_ShowsAnError()
    {
        _admin.GetAsync("a", Arg.Any<CancellationToken>()).Returns<PhotoModel?>(_ => throw new IOException());

        var cut = RenderFor("a");

        Assert.Contains("couldn't be loaded", cut.Find(".edit-photo-error").TextContent);
    }

    [Fact]
    public void LinksBackToTheGalleryAndManagePage()
    {
        _admin.GetAsync("a", Arg.Any<CancellationToken>()).Returns(Photo("a"));

        var links = RenderFor("a").FindAll(".edit-photo-links a").Select(a => a.GetAttribute("href")).ToArray();

        Assert.Equal(["/photography", "/photography/manage"], links);
    }
}

public class PhotographyEditLinkTests : UiTestContext
{
    private static readonly PhotoModel[] Gallery =
    [
        new() { Id = "one", File = "one.jpg", Title = "Canyon Rim" },
        new() { Id = "two", File = "two.jpg", Title = "Harbor Lights" },
    ];

    public PhotographyEditLinkTests() => Photos.GetGalleryAsync().Returns(new PhotoGallery(Gallery));

    [Fact]
    public void Visitors_DoNotSeeEditIcons()
    {
        var cut = Render<Photography>();

        Assert.Equal(2, cut.FindAll(".photo-tile").Count);
        Assert.Empty(cut.FindAll(".photo-tile-edit"));
    }

    [Fact]
    public void SignedInNonOwners_DoNotSeeEditIcons()
    {
        SignInAsSomeoneElse();

        Assert.Empty(Render<Photography>().FindAll(".photo-tile-edit"));
    }

    [Fact]
    public void Owner_SeesAnEditIconOnEveryPhoto_LinkingToItsEditPage()
    {
        SignInAsAdmin();

        var icons = Render<Photography>().FindAll(".photo-tile .photo-tile-edit");

        Assert.Equal(["/photography/edit/one", "/photography/edit/two"], icons.Select(a => a.GetAttribute("href")));
        Assert.Equal("Edit Canyon Rim", icons[0].GetAttribute("aria-label"));
        Assert.NotNull(icons[0].QuerySelector("i.fa-pen"));
    }

    [Fact]
    public void Owner_CanAlsoEditFromTheLightbox()
    {
        SignInAsAdmin();
        var cut = Render<Photography>();

        cut.FindAll(".photo-tile-button")[1].Click();

        Assert.Equal("/photography/edit/two", cut.Find(".photo-lightbox-edit").GetAttribute("href"));
    }

    [Fact]
    public void Visitors_DoNotSeeTheLightboxEditLink()
    {
        var cut = Render<Photography>();

        cut.FindAll(".photo-tile-button")[0].Click();

        Assert.NotNull(cut.Find(".photo-lightbox"));
        Assert.Empty(cut.FindAll(".photo-lightbox-edit"));
    }
}
