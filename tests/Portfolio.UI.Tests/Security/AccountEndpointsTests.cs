using Portfolio.UI.Security;

namespace Portfolio.UI.Tests.Security;

public class AccountEndpointsTests
{
    [Theory]
    [InlineData("/", "/")]
    [InlineData("/collectible/add", "/collectible/add")]
    [InlineData("/collectible/1/42?tab=photos", "/collectible/1/42?tab=photos")]
    public void LocalPaths_AreKept(string url, string expected)
    {
        Assert.Equal(expected, AccountEndpoints.LocalPathOrHome(url));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example/")]
    [InlineData("/\\evil.example/")]
    [InlineData("collectible/add")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/ok\r\nLocation: https://evil.example/")]
    public void AnythingElse_GoesHome(string? url)
    {
        Assert.Equal("/", AccountEndpoints.LocalPathOrHome(url));
    }

    [Fact]
    public void SignInUrl_ReturnsToTheGivenPage()
    {
        Assert.Equal("/account/signin?returnUrl=%2Fcollectible%2Fadd", AccountEndpoints.SignInUrl("/collectible/add"));
    }

    [Fact]
    public void SignInUrl_SendsUnsafeReturnPathsHome()
    {
        Assert.Equal("/account/signin?returnUrl=%2F", AccountEndpoints.SignInUrl("//evil.example/"));
    }

    [Fact]
    public void SignOutUrl_ReturnsToTheGivenPage()
    {
        Assert.Equal("/account/signout?returnUrl=%2Fcollectibles", AccountEndpoints.SignOutUrl("/collectibles"));
    }
}
