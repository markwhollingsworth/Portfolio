using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Identity.Web;

namespace Portfolio.UI.Security
{
    /// <summary>
    /// Who may add collectibles and photos: users signed in through Microsoft Entra whose object id is listed in
    /// "CollectibleAdmin:ObjectIds" (comma or semicolon separated) and whose tenant is the one in "EntraSignIn:TenantId".
    /// With no ids configured, nobody is an admin.
    /// </summary>
    public static class CollectibleAdmin
    {
        public const string PolicyName = "CollectibleAdmin";

        public static void AddPolicy(AuthorizationOptions options, IConfiguration configuration)
        {
            options.AddPolicy(PolicyName, policy => policy
                .RequireAuthenticatedUser()
                .RequireAssertion(context => IsAdmin(context.User, configuration)));
        }

        public static bool IsAdmin(ClaimsPrincipal? user, IConfiguration configuration)
        {
            if (user?.Identity?.IsAuthenticated != true)
                return false;

            var tenantId = configuration["EntraSignIn:TenantId"];
            if (string.IsNullOrWhiteSpace(tenantId) || !string.Equals(user.GetTenantId(), tenantId, StringComparison.OrdinalIgnoreCase))
                return false;

            var objectId = user.GetObjectId();
            return !string.IsNullOrWhiteSpace(objectId) && AdminObjectIds(configuration).Contains(objectId);
        }

        private static HashSet<string> AdminObjectIds(IConfiguration configuration) =>
            (configuration["CollectibleAdmin:ObjectIds"] ?? string.Empty)
                .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
