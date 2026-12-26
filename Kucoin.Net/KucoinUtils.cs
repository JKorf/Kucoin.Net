using CryptoExchange.Net.SharedApis;
using Kucoin.Net.Enums;

namespace Kucoin.Net
{
    internal static class KucoinUtils
    {
        internal static KlineInterval GetKlineInterval(SharedKlineInterval interval)
        {
            // The int value of OneMonth is 30 days in SharedKlineInterval and 31 days in KlineInterval
            if (interval == SharedKlineInterval.OneMonth)
                return KlineInterval.OneMonth;

            return (KlineInterval)interval;
        }
    }
}
