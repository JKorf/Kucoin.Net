namespace Kucoin.Net.Objects.Models.Unified
{
    /// <summary>
    /// Small balances eligible for conversion
    /// </summary>
    public record KucoinUaSmallBalanceCurrencies
    {
        /// <summary>
        /// ["<c>targetCurrency</c>"] Supported target assets
        /// </summary>
        [JsonPropertyName("targetCurrency")]
        public string[] TargetAssets { get; set; } = [];
        /// <summary>
        /// ["<c>totalTargetAmount</c>"] Total estimated amount of the target asset, if provided
        /// </summary>
        [JsonPropertyName("totalTargetAmount")]
        public decimal? TotalTargetQuantity { get; set; }
        /// <summary>
        /// ["<c>currencies</c>"] Assets eligible for conversion
        /// </summary>
        [JsonPropertyName("currencies")]
        public KucoinUaSmallBalanceCurrency[] Currencies { get; set; } = [];
    }
}
