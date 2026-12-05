using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Portfolio.UI.Security;

namespace Portfolio.UI.Tests.Security;

public class CollectibleAdminTests
{
    private const string Tenant = "11111111-1111-1111-1111-111111111111";
    private const string Owner = "22222222-2222-2222-2222-222222222222";

    private static IConfiguration Config(string? objectIds = Owner, string? tenant = Tenant) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["EntraSignIn:TenantId"] = tenant,
            ["CollectibleAdmin:ObjectIds"] = objectIds,
        }).Build();

    private static ClaimsPrincipal User(string? objectId, string? tenant = Tenant, bool authenticated = true, bool longClaimNames = false)
    {
        var claims = new List<Claim>();
        if (tenant != null)
            claims.Add(new Claim(longClaimNames ? "http://schemas.microsoft.com/identity/claims/tenantid" : "tid", tenant));
        if (objectId != null)
            claims.Add(new Claim(longClaimNames ? "http://schemas.microsoft.com/identity/claims/objectidentifier" : "oid", objectId));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticated ? "Test" : null));
    }

    [Fact]
    public void TheOwner_IsAnAdmin()
    {
        Assert.True(CollectibleAdmin.IsAdmin(User(Owner), Config()));
    }

    [Fact]
    public void TheOwner_IsAnAdmin_WithTheLongClaimNames()
    {
        Assert.True(CollectibleAdmin.IsAdmin(User(Owner, longClaimNames: true), Config()));
    }

    [Fact]
    public void ObjectIds_AreComparedWithoutRegardToCase()
    {
        Assert.True(CollectibleAdmin.IsAdmin(User(Owner.ToUpperInvariant()), Config()));
    }

    [Fact]
    public void SeveralOwners_CanBeListed()
    {
        var config = Config($"aaaaaaaa-0000-0000-0000-000000000000; {Owner} ,");

        Assert.True(CollectibleAdmin.IsAdmin(User(Owner), config));
    }

    [Fact]
    public void SomeoneElse_IsNotAnAdmin()
    {
        Assert.False(CollectibleAdmin.IsAdmin(User("33333333-3333-3333-3333-333333333333"), Config()));
    }

    [Fact]
    public void TheOwnersObjectId_FromAnotherTenant_IsNotAnAdmin()
    {
        Assert.False(CollectibleAdmin.IsAdmin(User(Owner, tenant: "99999999-9999-9999-9999-999999999999"), Config()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void WithNoOwnersConfigured_NobodyIsAnAdmin(string? objectIds)
    {
        Assert.False(CollectibleAdmin.IsAdmin(User(Owner), Config(objectIds)));
    }

    [Fact]
    public void WithNoTenantConfigured_NobodyIsAnAdmin()
    {
        Assert.False(CollectibleAdmin.IsAdmin(User(Owner), Config(tenant: null)));
    }

    [Fact]
    public void SignedOutUsers_AreNotAdmins()
    {
        Assert.False(CollectibleAdmin.IsAdmin(User(Owner, authenticated: false), Config()));
        Assert.False(CollectibleAdmin.IsAdmin(null, Config()));
    }

    [Fact]
    public void UsersWithoutAnObjectId_AreNotAdmins()
    {
        Assert.False(CollectibleAdmin.IsAdmin(User(null), Config()));
    }

    [Fact]
    public async Task Policy_AllowsOnlyTheOwner()
    {
        var services = new ServiceCollection().AddLogging()
            .AddAuthorization(options => CollectibleAdmin.AddPolicy(options, Config()))
            .BuildServiceProvider();
        var authorization = services.GetRequiredService<IAuthorizationService>();

        Assert.True((await authorization.AuthorizeAsync(User(Owner), CollectibleAdmin.PolicyName)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(User("33333333-3333-3333-3333-333333333333"), CollectibleAdmin.PolicyName)).Succeeded);
        Assert.False((await authorization.AuthorizeAsync(User(Owner, authenticated: false), CollectibleAdmin.PolicyName)).Succeeded);
    }
}
