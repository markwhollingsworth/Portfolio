using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;

namespace Portfolio.UI.Tests.Security;

public class SignInOptionsTests
{
    private static OpenIdConnectOptions SignInOptions()
    {
        var appSettings = Path.Combine(FindRepoRoot(), "Portfolio.UI", "appsettings.json");
        var config = new ConfigurationBuilder()
            .AddJsonFile(appSettings)
            .AddInMemoryCollection(new Dictionary<string, string?> { ["EntraSignIn:ClientSecret"] = "test-secret" })
            .Build();

        var services = new ServiceCollection().AddLogging().AddSingleton<IConfiguration>(config);
        services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
            .AddMicrosoftIdentityWebApp(config.GetSection("EntraSignIn"));

        return services.BuildServiceProvider()
            .GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(OpenIdConnectDefaults.AuthenticationScheme);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Portfolio.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Portfolio.sln not found.");
    }

    // The app registration only allows the authorization code flow. Asking Entra for an
    // id_token in the redirect fails with AADSTS700054.
    [Fact]
    public void SignIn_UsesTheAuthorizationCodeFlow()
    {
        Assert.Equal("code", SignInOptions().ResponseType);
    }

    [Fact]
    public void SignIn_ReturnsToTheRegisteredCallbackPaths()
    {
        var options = SignInOptions();

        Assert.Equal("/signin-oidc", options.CallbackPath);
        Assert.Equal("/signout-callback-oidc", options.SignedOutCallbackPath);
    }
}
