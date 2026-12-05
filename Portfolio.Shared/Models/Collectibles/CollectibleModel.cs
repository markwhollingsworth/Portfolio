using Portfolio.Shared.Enums;

namespace Portfolio.Shared.Models
{
    public class CollectibleModel
    {
        public int Id { get; set; }
        public string? Year { get; set; }
        public decimal ListPrice { get; set; } = 0;
        public required string Description { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public bool IsForSale { get; set; }
        public CollectibleType CollectibleType { get; set; }
        public int? MintId { get; set; }
        public int? DenominationId { get; set; }
        public int? GradingCompanyId { get; set; }
        public string LongDescription { get; set; } = string.Empty;
        /// <summary>The first photo's URL, when the list query includes it. Null when the item has no photos.</summary>
        public string? ImageUrl { get; set; }
    }
}