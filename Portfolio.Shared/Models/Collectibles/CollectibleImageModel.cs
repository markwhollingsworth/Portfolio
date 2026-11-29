namespace Portfolio.Shared.Models
{
    /// <summary>
    /// Represents an image stored in Azure Blob Storage for a collectible item
    /// </summary>
    public class CollectibleImageModel
    {
        public int Id { get; set; }
        public string Url { get; set; } = string.Empty;

        // Flexible reference - can be CoinId, CurrencyId, etc.
        public int CollectibleId { get; set; }

        // CollectibleType: 1 = Coin, 2 = Currency, etc.
        public int CollectibleType { get; set; }

        // Optional: for ordering images
        public int DisplayOrder { get; set; } = 0;

        // Optional: image metadata
        public bool IsPrimary { get; set; } = false;
        public string? AltText { get; set; }
    }
}
