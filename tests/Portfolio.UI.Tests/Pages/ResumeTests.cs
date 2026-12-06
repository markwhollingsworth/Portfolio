using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.UI.Pages;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class ResumeTests : UiTestContext
{
    [Fact]
    public void IsRoutedAtResume()
    {
        var route = Assert.Single(typeof(Resume).GetCustomAttributes(typeof(RouteAttribute), false).Cast<RouteAttribute>());
        Assert.Equal("/resume", route.Template);
    }

    [Fact]
    public void RendersProfile_ExperienceAndSkills()
    {
        var cut = Render<Resume>();

        Assert.Equal("Mark Hollingsworth", cut.Find("h1").TextContent);
        Assert.Contains("Experience", cut.Markup);
        Assert.Contains("Brinks Home Security", cut.Markup);
        Assert.Contains("U-Haul", cut.Markup);
        Assert.Contains("Skills", cut.Markup);
        Assert.Contains("Dapper", cut.Markup);
    }

    [Theory]
    [InlineData("(1 Year 4 months)")]   // SRP: Mar 2022 - Jul 2023
    [InlineData("(3 Years 4 months)")]  // Hypur: Sep 2018 - Jan 2022
    [InlineData("(1 Year 6 months)")]   // Genius Avenue: Mar 2017 - Sep 2018
    [InlineData("(4 Years 10 months)")] // U-Haul: May 2012 - Mar 2017
    public void ShowsDurationForEachPastJob(string duration)
    {
        Assert.Contains(duration, Render<Resume>().Markup);
    }

    [Fact]
    public void InitializesResumePagePlugins_OnceAfterFirstRender()
    {
        var cut = Render<Resume>();

        Eventually.True(() => JSInterop.Invocations.Any(i => i.Identifier == "interop.initializeResumePagePlugins"));
        cut.Render();
        Assert.Single(JSInterop.Invocations, i => i.Identifier == "interop.initializeResumePagePlugins");
    }

    [Fact]
    public void ContactInformation_ScrollsToTheFooterContactInfo()
    {
        var cut = Render<Resume>();

        var link = cut.Find("#resumeContactLink");
        Assert.Equal("#footerContact", link.GetAttribute("href"));
        Assert.Contains("Contact Information", link.TextContent);

        link.Click();

        var call = Assert.Single(JSInterop.Invocations, i => i.Identifier == "interop.scrollToId");
        Assert.Equal(Resume.ContactSectionId, call.Arguments[0]);
        Assert.Equal("footerContact", Resume.ContactSectionId);
        Assert.DoesNotContain("say-hello", cut.Markup);
    }

    [Fact]
    public void DownloadResume_CallsJsWithConfiguredUrl()
    {
        var cut = Render<Resume>();

        cut.FindAll("a").Single(a => a.TextContent.Contains("Download Resume")).Click();

        var call = Assert.Single(JSInterop.Invocations, i => i.Identifier == "downloadFile");
        Assert.Equal("https://example.test/resume.pdf", call.Arguments[0]);
        Assert.Equal("Mark_Hollingsworth_Resume.pdf", call.Arguments[1]);
        Assert.Contains("Download Resume", cut.Markup);
    }

    [Fact]
    public void ShowsDownloadingState_WhileDownloadIsInProgress()
    {
        var download = JSInterop.SetupVoid("downloadFile", _ => true);
        var cut = Render<Resume>();

        cut.FindAll("a").Single(a => a.TextContent.Contains("Download Resume")).Click();
        Assert.Contains("Downloading...", cut.Markup);

        download.SetVoidResult();
        cut.WaitForAssertion(() => Assert.Contains("Download Resume", cut.Markup));
    }

    [Fact]
    public void HidesDownloadLink_WhenResumeUrlIsNotConfigured()
    {
        Settings["ResumeUrl"] = null;

        var cut = Render<Resume>();

        Assert.DoesNotContain(cut.FindAll("a"), a => a.TextContent.Contains("Download Resume"));
        Assert.Contains("Download Resume (Unavailable)", cut.Markup);
    }
}

public class AboutRedirectTests : UiTestContext
{
    [Fact]
    public void IsRoutedAtTheOldAboutUrl()
    {
        var route = Assert.Single(typeof(AboutRedirect).GetCustomAttributes(typeof(RouteAttribute), false).Cast<RouteAttribute>());
        Assert.Equal("/about", route.Template);
    }

    [Fact]
    public void SendsOldAboutLinksToResume_WithoutAddingAHistoryEntry()
    {
        var navigation = Services.GetRequiredService<BunitNavigationManager>();
        navigation.NavigateTo("/about");

        Render<AboutRedirect>();

        Assert.Equal("http://localhost/resume", navigation.Uri);
        var latest = navigation.History.First();
        Assert.Equal("/resume", latest.Uri);
        Assert.True(latest.Options.ReplaceHistoryEntry);
    }
}
