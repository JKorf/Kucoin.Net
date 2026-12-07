using Kucoin.Net.Enums;

namespace Kucoin.Net.Objects.Models.Unified
{
    /// <summary>
    /// A source asset and its small-balance conversion amounts
    /// </summary>
    public record KucoinUaSmallBalanceCurrency
    {
        /// <summary>
        /// ["<c>currency</c>"] Source asset
        /// </summary>
        [JsonPropertyName("currency")]
        public string Asset { get; set; } = string.Empty;
        /// <summary>
        /// ["<c>amount</c>"] Quantity of the source asset
        /// </summary>
        [JsonPropertyName("amount")]
        public decimal Quantity { get; set; }
        /// <summary>
        /// ["<c>targetAmount</c>"] Estimated or converted quantity of the target asset
        /// </summary>
        [JsonPropertyName("targetAmount")]
        public decimal TargetQuantity { get; set; }
        /// <summary>
        /// ["<c>feeAmount</c>"] Fee in the target asset
        /// </summary>
        [JsonPropertyName("feeAmount")]
        public decimal FeeQuantity { get; set; }
        /// <summary>
        /// ["<c>status</c>"] Conversion status, if an order has been submitted
        /// </summary>
        [JsonPropertyName("status")]
        public SmallBalanceCurrencyStatus? Status { get; set; }
    }
}
