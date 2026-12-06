using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.UI.Services;

namespace Portfolio.UI.Tests.TestHelpers;

/// <summary>
/// The real site running in memory. Pages are rendered on the server, so the database and photo storage are
/// replaced with substitutes: tests never reach Azure, and can choose what the pages are given.
/// </summary>
public sealed class TestSite : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory;

    public IPortfolioService Portfolio { get; } = Substitute.For<IPortfolioService>();

    public IPhotoService Photos { get; } = Substitute.For<IPhotoService>();

    public TestSite(string environment = "Production", Action<IServiceCollection>? services = null)
    {
        Photos.GetGalleryAsync().Returns(PhotoGallery.Empty);

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureTestServices(s =>
            {
                s.AddSingleton(Portfolio);
                s.AddSingleton(Photos);
                services?.Invoke(s);
            });
        });
    }

    /// <summary>A client that reports redirects instead of following them.</summary>
    public HttpClient Client() => _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    public void Dispose() => _factory.Dispose();
}
