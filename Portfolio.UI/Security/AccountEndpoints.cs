using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

namespace Portfolio.UI.Security
{
    /// <summary>
    /// Sign-in and sign-out through Microsoft Entra. Both take a returnUrl, which must be a path on this site.
    /// </summary>
    public static class AccountEndpoints
    {
        public const string SignInPath = "/account/signin";
        public const string SignOutPath = "/account/signout";

        public static void MapAccountEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapGet(SignInPath, (string? returnUrl) =>
                Results.Challenge(
                    new AuthenticationProperties { RedirectUri = LocalPathOrHome(returnUrl) },
                    [OpenIdConnectDefaults.AuthenticationScheme]));

            app.MapGet(SignOutPath, (string? returnUrl) =>
                Results.SignOut(
                    new AuthenticationProperties { RedirectUri = LocalPathOrHome(returnUrl) },
                    [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme]));
        }

        /// <summary>
        /// Returns the url when it is a path on this site, otherwise "/". Stops the endpoints redirecting to other sites.
        /// </summary>
        public static string LocalPathOrHome(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return "/";

            // "/x" is local; "//host" and "/\host" are treated by browsers as other sites.
            var isLocal = url[0] == '/'
                && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'))
                && !url.Any(char.IsControl);

            return isLocal ? url : "/";
        }

        /// <summary>The sign-in link for a page, returning to it afterwards.</summary>
        public static string SignInUrl(string returnPath) => $"{SignInPath}?returnUrl={Uri.EscapeDataString(LocalPathOrHome(returnPath))}";

        public static string SignOutUrl(string returnPath) => $"{SignOutPath}?returnUrl={Uri.EscapeDataString(LocalPathOrHome(returnPath))}";
    }
}
