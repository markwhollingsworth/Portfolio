using System.ComponentModel.DataAnnotations;

namespace Portfolio.Shared.Requests.Collectibles
{
    /// <summary>An existing collectible's details as the owner edits them.</summary>
    public class UpdateCollectibleRequest : AddCollectibleRequest
    {
        public int Id { get; set; }

        /// <summary>The longer text shown under the Description tab of the item's page.</summary>
        [MaxLength(5000)]
        public string? LongDescription { get; set; }
    }
}
