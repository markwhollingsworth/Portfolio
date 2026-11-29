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

        public static string GetMapTitle(MapModel map)
        {
            var date = string.IsNullOrWhiteSpace(map.Month)
                ? $"{map.Year}"
                : $"{map.Month} {map.Year}";

            return $"{date} {map.Description}";
        }

        #endregion Methods
    }
}