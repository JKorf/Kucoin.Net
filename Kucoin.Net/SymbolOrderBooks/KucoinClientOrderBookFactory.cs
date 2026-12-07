using Kucoin.Net.Interfaces.Clients;
using CryptoExchange.Net.OrderBook.V2;
using CryptoExchange.Net.OrderBook.V2.Interfaces;
using CryptoExchange.Net.SharedApis;
using Microsoft.Extensions.Logging;
using System;

namespace Kucoin.Net.SymbolOrderBooks
{
    /// <summary>
    /// Client order book factory
    /// </summary>
    public class KucoinClientOrderBookFactory : ClientOrderBookFactory, IClientOrderBookFactory
    {
        /// <summary>
        /// ctor
        /// </summary>
        public KucoinClientOrderBookFactory(ILoggerFactory logger, IKucoinSharedApiClient api) : base(logger, api)
        {
        }

        /// <inheritdoc />
        public override IClientOrderBook Create(SharedSymbol symbol, int? levels = null, ExchangeParameters? exchangeParameters = null)
        {
            var config = new BookConfig(levels, levels)
            {
            };
            return Create(symbol, config, exchangeParameters);
        }
    }
}
