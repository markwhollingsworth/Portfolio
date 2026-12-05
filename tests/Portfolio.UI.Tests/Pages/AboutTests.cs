using Portfolio.UI.Pages;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class AboutTests : UiTestContext
{
    [Fact]
    public void RendersProfile_ExperienceAndSkills()
    {
        var cut = Render<About>();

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
        Assert.Contains(duration, Render<About>().Markup);
    }

    [Fact]
    public void InitializesAboutPagePlugins_OnceAfterFirstRender()
    {
        var cut = Render<About>();

        Eventually.True(() => JSInterop.Invocations.Any(i => i.Identifier == "interop.initializeAboutPagePlugins"));
        cut.Render();
        Assert.Single(JSInterop.Invocations, i => i.Identifier == "interop.initializeAboutPagePlugins");
    }

    [Fact]
    public void DownloadResume_CallsJsWithConfiguredUrl()
    {
        var cut = Render<About>();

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
        var cut = Render<About>();

        cut.FindAll("a").Single(a => a.TextContent.Contains("Download Resume")).Click();
        Assert.Contains("Downloading...", cut.Markup);

        download.SetVoidResult();
        cut.WaitForAssertion(() => Assert.Contains("Download Resume", cut.Markup));
    }

    [Fact]
    public void HidesDownloadLink_WhenResumeUrlIsNotConfigured()
    {
        Settings["ResumeUrl"] = null;

        var cut = Render<About>();

        Assert.DoesNotContain(cut.FindAll("a"), a => a.TextContent.Contains("Download Resume"));
        Assert.Contains("Download Resume (Unavailable)", cut.Markup);
    }
}

public class ResumeTests : UiTestContext
{
    [Fact]
    public void ShowsLoadingIndicator_ThenTheConvertedResume()
    {
        var html = new TaskCompletionSource<Microsoft.AspNetCore.Components.MarkupString>();
        Portfolio.ConvertDocumentToHtmlAsync("ResumeUrl").Returns(html.Task);

        var cut = Render<Resume>();
        Assert.Equal("Loading resume…", cut.FindComponent<LoadingIndicator>().Instance.Text);

        html.SetResult(new("<h2 id='resume'>Work history</h2>"));

        cut.WaitForAssertion(() => Assert.Equal("Work history", cut.Find("#resume").TextContent));
        Assert.Empty(cut.FindComponents<LoadingIndicator>());
    }

    [Fact]
    public void ShowsErrorMessage_WhenConversionThrows()
    {
        Portfolio.ConvertDocumentToHtmlAsync(Arg.Any<string>())
            .Returns<Microsoft.AspNetCore.Components.MarkupString>(_ => throw new InvalidOperationException("boom"));

        var cut = Render<Resume>();

        cut.WaitForAssertion(() => Assert.Contains("Failed to load resume. Please try again later.", cut.Find(".alert-danger").TextContent));
    }
}
