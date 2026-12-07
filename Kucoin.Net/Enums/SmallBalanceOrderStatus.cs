using CryptoExchange.Net.Attributes;

namespace Kucoin.Net.Enums
{
    /// <summary>
    /// Small-balance conversion order status
    /// </summary>
    [JsonConverter(typeof(EnumConverter<SmallBalanceOrderStatus>))]
    public enum SmallBalanceOrderStatus
    {
        /// <summary>
        /// ["<c>UNFINISHED</c>"] The order is still being processed
        /// </summary>
        [Map("UNFINISHED")]
        Unfinished,
        /// <summary>
        /// ["<c>FINISHED</c>"] The order has finished processing
        /// </summary>
        [Map("FINISHED")]
        Finished
    }
}
