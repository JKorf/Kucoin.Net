using Kucoin.Net.Converters;
using Kucoin.Net.Enums;
using System;

namespace Kucoin.Net.Objects.Models.Unified
{
    /// <summary>
    /// Small-balance conversion order
    /// </summary>
    public record KucoinUaSmallBalanceOrder
    {
        /// <summary>
        /// ["<c>orderId</c>"] Exchange order ID
        /// </summary>
        [JsonPropertyName("orderId")]
        public string OrderId { get; set; } = string.Empty;
        /// <summary>
        /// ["<c>clientOrderId</c>"] Client-supplied order ID, if available
        /// </summary>
        [JsonPropertyName("clientOrderId")]
        public string? ClientOrderId { get; set; }
        /// <summary>
        /// ["<c>accountType</c>"] Account type
        /// </summary>
        [JsonPropertyName("accountType")]
        public UnifiedAccountType AccountType { get; set; }
        /// <summary>
        /// ["<c>targetCurrency</c>"] Target assets
        /// </summary>
        [JsonPropertyName("targetCurrency")]
        [JsonConverter(typeof(SmallBalanceTargetAssetsConverter))]
        public string[] TargetAssets { get; set; } = [];
        /// <summary>
        /// ["<c>totalTargetAmount</c>"] Total quantity of the target asset after fees. Zero while the order is unfinished
        /// </summary>
        [JsonPropertyName("totalTargetAmount")]
        public decimal TotalTargetQuantity { get; set; }
        /// <summary>
        /// ["<c>status</c>"] Order status
        /// </summary>
        [JsonPropertyName("status")]
        public SmallBalanceOrderStatus Status { get; set; }
        /// <summary>
        /// ["<c>orderTime</c>"] Order creation time
        /// </summary>
        [JsonPropertyName("orderTime")]
        public DateTime OrderTime { get; set; }
        /// <summary>
        /// ["<c>items</c>"] Per-asset conversion results
        /// </summary>
        [JsonPropertyName("items")]
        public KucoinUaSmallBalanceCurrency[] Items { get; set; } = [];
    }
}
