using Bunit.TestDoubles;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using Portfolio.UI.Security;
using Portfolio.UI.Services;
using Portfolio.UI.Services.Images;

namespace Portfolio.UI.Tests.TestHelpers;

/// <summary>
/// A bUnit context with the services every page needs: a substitute IPortfolioService,
/// in-memory configuration and loose JS interop (unplanned JS calls succeed and are recorded).
/// </summary>
public abstract class UiTestContext : BunitContext
{
    protected IPortfolioService Portfolio { get; } = Substitute.For<IPortfolioService>();
    protected IPhotoService Photos { get; } = Substitute.For<IPhotoService>();
    protected Dictionary<string, string?> Settings { get; } = new();

    static UiTestContext()
    {
        // bUnit waits 1 second by default, which is too tight when test assemblies run in parallel on a busy CI agent.
        DefaultWaitTimeout = TimeSpan.FromSeconds(10);
    }

    protected const string TenantId = "11111111-1111-1111-1111-111111111111";
    protected const string AdminObjectId = "22222222-2222-2222-2222-222222222222";

    /// <summary>Signed out unless a test calls <see cref="SignInAsAdmin"/> or <see cref="SignInAsSomeoneElse"/>.</summary>
    protected BunitAuthorizationContext Auth { get; }

    protected ICollectibleImageUploader ImageUploader { get; } = Substitute.For<ICollectibleImageUploader>();

    protected ICollectibleDeleter Deleter { get; } = Substitute.For<ICollectibleDeleter>();

    protected void SignInAsAdmin() => SignInAs(AdminObjectId, CollectibleAdmin.PolicyName);

    protected void SignInAsSomeoneElse() => SignInAs("33333333-3333-3333-3333-333333333333");

    private void SignInAs(string objectId, params string[] policies)
    {
        Auth.SetAuthorized("Test user");
        Auth.SetClaims(new Claim("tid", TenantId), new Claim("oid", objectId));
        Auth.SetPolicies(policies);
    }

    /// <summary>Stands in for the state the server render hands to the live render (see PrerenderedData).</summary>
    protected BunitPersistentComponentState PersistentState { get; }

    protected UiTestContext()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Auth = AddAuthorization();
        Settings["EntraSignIn:TenantId"] = TenantId;
        Settings["CollectibleAdmin:ObjectIds"] = AdminObjectId;
        Services.AddSingleton(ImageUploader);
        Services.AddSingleton(Deleter);
        Services.AddSingleton(Portfolio);
        Photos.GetGalleryAsync().Returns(PhotoGallery.Empty);
        Services.AddSingleton(Photos);
        PersistentState = AddBunitPersistentComponentState();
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
