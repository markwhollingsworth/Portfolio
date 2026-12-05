using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.UI.Pages;
using Portfolio.UI.Tests.TestHelpers;

namespace Portfolio.UI.Tests.Pages;

public class RedirectToSignInTests : UiTestContext
{
    [Fact]
    public void SendsTheVisitorToSignIn_AndBackToTheRequestedPage()
    {
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/collectible/add");

        Render<RedirectToSignIn>();

        Assert.Equal("http://localhost/account/signin?returnUrl=%2Fcollectible%2Fadd", navigation.Uri);
    }
}
