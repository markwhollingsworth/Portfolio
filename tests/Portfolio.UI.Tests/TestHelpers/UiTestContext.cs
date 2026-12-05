using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.UI.Services;

namespace Portfolio.UI.Tests.TestHelpers;

/// <summary>
/// A bUnit context with the services every page needs: a substitute IPortfolioService,
/// in-memory configuration and loose JS interop (unplanned JS calls succeed and are recorded).
/// </summary>
public abstract class UiTestContext : BunitContext
{
    protected IPortfolioService Portfolio { get; } = Substitute.For<IPortfolioService>();
    protected IPhotoService Photos { get; } = Substitute.For<IPhotoService>();
    protected Dictionary<string, string?> Settings { get; } = new() { ["ResumeUrl"] = "https://example.test/resume.pdf" };

    static UiTestContext()
    {
        // bUnit waits 1 second by default, which is too tight when test assemblies run in parallel on a busy CI agent.
        DefaultWaitTimeout = TimeSpan.FromSeconds(10);
    }

    protected UiTestContext()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(Portfolio);
        Photos.GetGalleryAsync().Returns(PhotoGallery.Empty);
        Services.AddSingleton(Photos);
        Services.AddSingleton<IConfiguration>(_ => new ConfigurationBuilder().AddInMemoryCollection(Settings).Build());
    }
}

public static class Eventually
{
    /// <summary>
    /// Polls until the condition holds. Use it for work that finishes after a Task.Delay without
    /// re-rendering (such as JS interop calls), which bUnit's WaitFor helpers would not notice.
    /// </summary>
    public static void True(Func<bool> condition, int timeoutMs = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (!condition())
        {
            if (DateTime.UtcNow > deadline) Assert.Fail("Condition was not met before the timeout.");
            Thread.Sleep(20);
        }
    }
}
