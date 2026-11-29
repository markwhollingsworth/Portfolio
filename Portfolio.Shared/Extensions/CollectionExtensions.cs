using Portfolio.Shared.Enums;
using Portfolio.Shared.Models;

namespace Portfolio.Shared.Extensions
{
    /// <summary>
    /// Extension methods for collections
    /// </summary>
    public static class CollectiblesExtensions
    {
        /// <summary>
        /// Checks if a collectible is marked as favorite
        /// </summary>
        /// <param name="favorites">The collection of favorite item IDs</param>
        /// <param name="collectibleId">The collectible ID to check</param>
        /// <returns>True if the collectible is in the favorites collection</returns>
        public static bool IsFavorite(this HashSet<int> favorites, int collectibleId)
        {
            return favorites?.Contains(collectibleId) ?? false;
        }

        /// <summary>
        /// Toggles a collectible's favorite status
        /// </summary>
        /// <param name="favorites">The collection of favorite item IDs</param>
        /// <param name="collectibleId">The collectible ID to toggle</param>
        /// <returns>True if the item is now a favorite, false if it was removed</returns>
        public static bool ToggleFavorite(this ICollection<int> favorites, int collectibleId)
        {
            if (favorites == null)
                throw new ArgumentNullException(nameof(favorites));

            if (favorites.Contains(collectibleId))
            {
                favorites.Remove(collectibleId);
                return false;
            }
            else
            {
                favorites.Add(collectibleId);
                return true;
            }
        }

        /// <summary>
        /// Adds multiple items to favorites
        /// </summary>
        /// <param name="favorites">The collection of favorite item IDs</param>
        /// <param name="collectibleIds">The collectible IDs to add</param>
        public static void AddFavorites(this ICollection<int> favorites, params int[] collectibleIds)
        {
            if (favorites == null)
                throw new ArgumentNullException(nameof(favorites));

            foreach (var id in collectibleIds)
            {
                if (!favorites.Contains(id))
                {
                    favorites.Add(id);
                }
            }
        }

        /// <summary>
        /// Removes multiple items from favorites
        /// </summary>
        /// <param name="favorites">The collection of favorite item IDs</param>
        /// <param name="collectibleIds">The collectible IDs to remove</param>
        public static void RemoveFavorites(this ICollection<int> favorites, params int[] collectibleIds)
        {
            if (favorites == null)
                throw new ArgumentNullException(nameof(favorites));

            foreach (var id in collectibleIds)
            {
                favorites.Remove(id);
            }
        }

        public static string ToCollectibleTypeName(this CollectibleModel model)
        {
            var collectibleType = string.Empty; 
            switch (model.CollectibleType)
            {
                case CollectibleType.Unknown:
                    collectibleType = "Unknown";
                    break;
                case CollectibleType.Coin:
                    collectibleType = "Coin";
                    break;
                case CollectibleType.Currency:
                    collectibleType = "Currency";
                    break;
                default:
                    collectibleType = "Unknown";
                    break;
            }

            return collectibleType;
        }

        public static string ToCollectibleUrl(this CollectibleModel collectible)
        {
            return $"/collectible/{(int)collectible.CollectibleType}/{collectible.Id}";
        }

        public static string ToListPrice(this CollectibleModel collectible)
        {
            return collectible.ListPrice.ToString("C2");
        }

    }
}
