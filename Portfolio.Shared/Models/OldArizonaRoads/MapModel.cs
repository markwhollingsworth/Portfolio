using Portfolio.Shared.Extensions;

namespace Portfolio.Shared.Models
{
    public class MapModel
    {
        public int Id { get; set; }
        public string? Year { get; set; }
        public string? Month { get; set; }
        public string? State { get; set; }
        public string? Url { get; set; }
        public string? Description { get; set; }
        public string? Source { get; set; }
        public string? ImageUrl { get; set; }
        public string? LongDescription { get; set; }

        #region Methods

        public static string GetMapDate(MapModel map)
        {
            return string.IsNullOrWhiteSpace(map.Month)
                ? $"{map.Year}"
                : $"{map.Month} {map.Year}";
        }

        public static string GetMapDescription(MapModel map)
        {
            var descriptions = new Dictionary<string, string>
            {
                { "Highway map", "Explore the Arizona highway system as it existed during this period. This historical map provides insight into the state's transportation infrastructure and development." },
                { "Federal-aid", "This map shows federal-aid highway designations and routes in Arizona, documenting the partnership between state and federal transportation authorities." },
                { "Interstate", "View the development of Arizona's interstate highway system. These maps capture the evolution of modern high-speed transportation corridors." },
                { "Milepost", "A detailed milepost location map showing precise distance markers along Arizona's highway system, essential for navigation and planning." },
                { "Engineering", "This technical map displays engineering districts and maintenance sections, providing insight into the organizational structure of highway management." },
                { "vicinity", "A detailed regional map focusing on major metropolitan areas and their surrounding transportation networks in Arizona." }
            };

            foreach (var kvp in descriptions)
            {
                if (map.Description?.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase) == true)
                    return kvp.Value;
            }

            return "Discover Arizona's historical highway network through this archived map. This document provides valuable insight into the state's transportation history and development.";
        }

        public static string GetMapLink(int id) => $"/map/{id}";

        /// <summary>The map's date and description with every word capitalized, e.g. "1970 Casa Grande And Vicinity Map".</summary>
        public static string GetMapTitle(MapModel map)
        {
            var date = string.IsNullOrWhiteSpace(map.Month)
                ? $"{map.Year?.Trim()}"
                : $"{map.Month.Trim()} {map.Year?.Trim()}";

            return $"{date} {map.Description?.Trim()}".Trim().ToTitleWords();
        }

        /// <summary>The full state name for a postal abbreviation ("AZ" becomes "Arizona"). Anything else is returned trimmed.</summary>
        public static string GetStateName(string? state)
        {
            var trimmed = state?.Trim() ?? string.Empty;
            return StateNames.TryGetValue(trimmed, out var name) ? name : trimmed;
        }

        /// <summary>True when the map is of Arizona, whether its state is stored as "AZ" or "Arizona".</summary>
        public static bool IsArizona(string? state) => GetStateName(state).Equals("Arizona", StringComparison.OrdinalIgnoreCase);

        private static readonly Dictionary<string, string> StateNames = new(StringComparer.OrdinalIgnoreCase)
        {
            ["AL"] = "Alabama", ["AK"] = "Alaska", ["AZ"] = "Arizona", ["AR"] = "Arkansas", ["CA"] = "California",
            ["CO"] = "Colorado", ["CT"] = "Connecticut", ["DE"] = "Delaware", ["DC"] = "District of Columbia", ["FL"] = "Florida",
            ["GA"] = "Georgia", ["HI"] = "Hawaii", ["ID"] = "Idaho", ["IL"] = "Illinois", ["IN"] = "Indiana",
            ["IA"] = "Iowa", ["KS"] = "Kansas", ["KY"] = "Kentucky", ["LA"] = "Louisiana", ["ME"] = "Maine",
            ["MD"] = "Maryland", ["MA"] = "Massachusetts", ["MI"] = "Michigan", ["MN"] = "Minnesota", ["MS"] = "Mississippi",
            ["MO"] = "Missouri", ["MT"] = "Montana", ["NE"] = "Nebraska", ["NV"] = "Nevada", ["NH"] = "New Hampshire",
            ["NJ"] = "New Jersey", ["NM"] = "New Mexico", ["NY"] = "New York", ["NC"] = "North Carolina", ["ND"] = "North Dakota",
            ["OH"] = "Ohio", ["OK"] = "Oklahoma", ["OR"] = "Oregon", ["PA"] = "Pennsylvania", ["RI"] = "Rhode Island",
            ["SC"] = "South Carolina", ["SD"] = "South Dakota", ["TN"] = "Tennessee", ["TX"] = "Texas", ["UT"] = "Utah",
            ["VT"] = "Vermont", ["VA"] = "Virginia", ["WA"] = "Washington", ["WV"] = "West Virginia", ["WI"] = "Wisconsin",
            ["WY"] = "Wyoming",
        };

        #endregion Methods
    }
}