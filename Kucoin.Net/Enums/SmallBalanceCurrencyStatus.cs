using CryptoExchange.Net.Attributes;

namespace Kucoin.Net.Enums
{
    /// <summary>
    /// Small-balance conversion status for a source asset
    /// </summary>
    [JsonConverter(typeof(EnumConverter<SmallBalanceCurrencyStatus>))]
    public enum SmallBalanceCurrencyStatus
    {
        /// <summary>
        /// ["<c>PROCESSING</c>"] The conversion is being processed
        /// </summary>
        [Map("PROCESSING")]
        Processing,
        /// <summary>
        /// ["<c>SUCCESS</c>"] The conversion succeeded
        /// </summary>
        [Map("SUCCESS")]
        Success,
        /// <summary>
        /// ["<c>FAILURE</c>"] The conversion failed
        /// </summary>
        [Map("FAILURE")]
        Failure
    }
}
