using System.Text.RegularExpressions;

namespace Portfolio.Shared.Helpers
{
    public static class StringHelpers
    {
        public static string SanitizeSearchTerm(string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return string.Empty;

            }

            // Limit length
            if (searchTerm.Length > 150)
            {
                searchTerm = searchTerm.Substring(0, 150);
            }

            // Escape LIKE wildcards if you want literal matching
            searchTerm = searchTerm
                .Replace("[", "[[]")  // Escape brackets first
                .Replace("%", "[%]")
                .Replace("_", "[_]");

            // Remove potentially dangerous characters
            searchTerm = Regex.Replace(searchTerm, @"[^\w\s-]", "");

            return searchTerm.Trim();
        }
    }
}
