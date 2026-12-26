using CryptoExchange.Net.SharedApis;
using Kucoin.Net.Enums;

namespace Kucoin.Net
{
    internal static class KucoinUtils
    {
        /// <summary>
        /// Get the interval for a shared interval. A month is 30 days in the shared interval and 31 days in the KuCoin one
        /// </summary>
        public static KlineInterval GetKlineInterval(SharedKlineInterval interval)
            => interval == SharedKlineInterval.OneMonth ? KlineInterval.OneMonth : (KlineInterval)interval;
    }
}
