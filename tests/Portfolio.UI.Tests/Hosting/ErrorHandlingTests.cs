using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Portfolio.UI.Routing;
using Portfolio.UI.Services;

namespace Portfolio.UI.Tests.Hosting;

/// <summary>Runs the real request pipeline in memory to check the status codes and error pages visitors get.</summary>
public class ErrorHandlingTests
{
    private static WebApplicationFactory<Program> App(string environment, Action<IServiceCollection>? services = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureTestServices(s =>
            {
                // Pages render on the server, so keep them off the real database and photo storage.
                var photos = Substitute.For<IPhotoService>();
                photos.GetGalleryAsync().Returns(PhotoGallery.Empty);
                s.AddSingleton(Substitute.For<IPortfolioService>());
                s.AddSingleton(photos);
                services?.Invoke(s);
            });
        });

    private static HttpClient Client(WebApplicationFactory<Program> app) =>
        app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    [Theory]
    [InlineData("/")]
    [InlineData("/maps")]
    [InlineData("/MAPS/")]
    [InlineData("/map/12")]
    [InlineData("/collectibles")]
    [InlineData("/collectible/1/5")]
    [InlineData("/photography")]
    [InlineData("/resume")]
    public async Task KnownPages_Return200(string path)
    {
        using var app = App("Production");

        var response = await Client(app).GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/no-such-page")]
    [InlineData("/maps/extra")]
    [InlineData("/map/not-a-number")]
    [InlineData("/collectible/1")]
    public async Task UnknownAddresses_Return404_AndStillLoadTheAppForItsNotFoundPage(string path)
    {
        using var app = App("Production");

        var response = await Client(app).GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("_framework/blazor.server.js", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task MissingStaticFiles_Return404()
    {
        using var app = App("Production");

        Assert.Equal(HttpStatusCode.NotFound, (await Client(app).GetAsync("/css/no-such-file.css")).StatusCode);
    }

    [Fact]
    public async Task UnhandledException_InProduction_ShowsTheStyledErrorPage_With500()
    {
        // Resolving PageRoutes for the host page throws, standing in for any failure while handling a request.
        using var app = App("Production", services =>
            services.AddSingleton<PageRoutes>(_ => throw new InvalidOperationException("Secret connection details")));

        var response = await Client(app).GetAsync("/maps");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("<title>Unexpected Error | Mark Hollingsworth</title>", html);
        Assert.Contains("500!", html);
        Assert.Contains("UNEXPECTED ERROR", html);
        Assert.Contains("GO BACK TO HOME PAGE", html);
        Assert.Contains("id=\"serverErrorRequestId\"", html);
        Assert.Contains("css/theme-elements.css", html);
        Assert.DoesNotContain("Secret connection details", html);
        Assert.DoesNotContain("Development Mode", html);
        Assert.DoesNotContain("ASPNETCORE_ENVIRONMENT", html);
        Assert.DoesNotContain("Hollingsworth Numismatics", html);
        Assert.DoesNotContain("css/site.css", html);
        Assert.DoesNotContain("blazor.server.js", html);
    }

    [Theory]
    [InlineData("Production", false)]
    [InlineData("Development", true)]
    public void DetailedCircuitErrors_AreOnlySentToBrowsers_InDevelopment(string environment, bool expected)
    {
        using var app = App(environment);

        // Blazor's hub type is internal, so look up its options by reflection.
        var hubType = Type.GetType("Microsoft.AspNetCore.Components.Server.ComponentHub, Microsoft.AspNetCore.Components.Server", throwOnError: true)!;
        var optionsType = typeof(IOptions<>).MakeGenericType(typeof(HubOptions<>).MakeGenericType(hubType));
        var options = (HubOptions)optionsType.GetProperty("Value")!.GetValue(app.Services.GetRequiredService(optionsType))!;

        Assert.Equal(expected, options.EnableDetailedErrors);
    }
}
