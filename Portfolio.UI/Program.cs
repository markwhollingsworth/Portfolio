using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.Identity.Web;
using Portfolio.Shared.DataAccess;
using Portfolio.Shared.Interfaces;
using Portfolio.Shared.Interfaces.Collectibles;
using Portfolio.UI.Security;
using Portfolio.UI.Services;
using Portfolio.UI.Services.Images;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor().AddHubOptions(options =>
{
    options.ClientTimeoutInterval = TimeSpan.FromSeconds(60);
    options.EnableDetailedErrors = true;
    options.HandshakeTimeout = TimeSpan.FromSeconds(30);
    options.KeepAliveInterval = TimeSpan.FromSeconds(10);
    options.MaximumParallelInvocationsPerClient = 4;
    options.MaximumReceiveMessageSize = 64 * 1024;
    options.StreamBufferCapacity = 10;
    if (builder.Environment.IsDevelopment())
    {
        options.EnableDetailedErrors = true;
    }

});

builder.Services.AddSingleton<IMapDataAccess, MapDataAccess>();
builder.Services.AddSingleton<IMintDataAccess, MintDataAccess>();
builder.Services.AddSingleton<IDenominationDataAccess, DenominationDataAccess>();
builder.Services.AddSingleton<ICollectibleDataAccess, CollectibleDataAccess>();
builder.Services.AddSingleton<IGradingCompanyDataAccess, GradingCompanyDataAccess>();
builder.Services.AddSingleton<IPortfolioService, PortfolioService>();
builder.Services.AddSingleton<IPhotoService>(sp => new PhotoService(
    sp.GetRequiredService<IWebHostEnvironment>().WebRootFileProvider,
    sp.GetRequiredService<ILogger<PhotoService>>()));
builder.Services.AddSingleton<HttpClient>();

// Sign-in through Microsoft Entra, used only to add collectibles. The client secret comes from the
// EntraSignIn__ClientSecret app setting (or user secrets locally), never from appsettings.json.
builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("EntraSignIn"));
builder.Services.AddAuthorization(options => CollectibleAdmin.AddPolicy(options, builder.Configuration));
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddSingleton<ICollectibleImageStore, BlobCollectibleImageStore>();
builder.Services.AddScoped<ICollectibleImageUploader, CollectibleImageUploader>();
builder.Services.AddScoped<ICollectibleDeleter, CollectibleDeleter>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        // Photos rarely change, so browsers may keep them for a week instead of re-checking on every visit.
        if (ctx.Context.Request.Path.StartsWithSegments("/img/photography"))
        {
            ctx.Context.Response.Headers.CacheControl = "public,max-age=604800";
        }
    },
});
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapBlazorHub(options =>
{
    options.Transports = HttpTransportType.WebSockets | HttpTransportType.LongPolling;
});
app.MapControllers();
app.MapAccountEndpoints();
app.MapFallbackToPage("/_Host");
app.Run();
