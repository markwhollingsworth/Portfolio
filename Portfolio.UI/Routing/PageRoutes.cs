using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Components;

namespace Portfolio.UI.Routing
{
    /// <summary>
    /// The routes of the app's Blazor pages (their @page directives). The host page uses it to send a 404 status for
    /// addresses no page handles. The site renders in a Blazor circuit after the response has been sent, so the
    /// router alone can only show "not found", not set the status code.
    /// </summary>
    public sealed class PageRoutes
    {
        private readonly IReadOnlyList<string[]> _templates;

        public PageRoutes(Assembly assembly)
            : this(assembly.GetExportedTypes()
                .Where(t => typeof(IComponent).IsAssignableFrom(t))
                .SelectMany(t => t.GetCustomAttributes<RouteAttribute>(inherit: false))
                .Select(r => r.Template))
        {
        }

        public PageRoutes(IEnumerable<string> templates)
        {
            _templates = templates.Select(Segments).ToList();
        }

        /// <summary>True when a page's route matches the path. Matching ignores case and a trailing slash, like Blazor's router.</summary>
        public bool IsKnown(string? path)
        {
            var segments = Segments(path);
            return _templates.Any(template => Matches(template, segments));
        }

        private static string[] Segments(string? path) =>
            (path ?? string.Empty).Split('/', StringSplitOptions.RemoveEmptyEntries);

        private static bool Matches(string[] template, string[] path)
        {
            for (var i = 0; i < template.Length; i++)
            {
                var part = template[i];
                var isParameter = part.StartsWith('{') && part.EndsWith('}');

                if (isParameter && part.StartsWith("{*", StringComparison.Ordinal))
                    return true; // A catch-all takes the rest of the path, even none of it.

                if (i >= path.Length)
                    return isParameter && part.EndsWith("?}", StringComparison.Ordinal) && template.Skip(i).All(IsOptional);

                if (!isParameter)
                {
                    if (!string.Equals(part, Uri.UnescapeDataString(path[i]), StringComparison.OrdinalIgnoreCase))
                        return false;
                }
                else if (!SatisfiesConstraint(part, Uri.UnescapeDataString(path[i])))
                {
                    return false;
                }
            }

            return template.Length == path.Length;
        }

        private static bool IsOptional(string part) => part.StartsWith('{') && part.EndsWith("?}", StringComparison.Ordinal);

        private static bool SatisfiesConstraint(string parameter, string value)
        {
            var colon = parameter.IndexOf(':');
            if (colon < 0)
                return true;

            var constraint = parameter[(colon + 1)..^1].TrimEnd('?');
            return constraint.ToLowerInvariant() switch
            {
                "int" => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _),
                "long" => long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _),
                "bool" => bool.TryParse(value, out _),
                "guid" => Guid.TryParse(value, out _),
                "decimal" => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out _),
                "double" => double.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _),
                "float" => float.TryParse(value, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _),
                "datetime" => DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out _),
                _ => true, // An unrecognised constraint: let the router decide rather than send a false 404.
            };
        }
    }
}
