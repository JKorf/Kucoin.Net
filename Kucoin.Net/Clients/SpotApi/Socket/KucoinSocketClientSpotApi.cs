using CryptoExchange.Net;
using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Converters.MessageParsing;
using CryptoExchange.Net.Converters.MessageParsing.DynamicConverters;
using CryptoExchange.Net.Interfaces;
using CryptoExchange.Net.Logging.Extensions;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using CryptoExchange.Net.Sockets;
using CryptoExchange.Net.Sockets.Default;
using CryptoExchange.Net.Sockets.Interfaces;
using Kucoin.Net.Clients.FuturesApi;
using Kucoin.Net.Clients.MessageHandlers;
using Kucoin.Net.Enums;
using Kucoin.Net.Interfaces.Clients.SpotApi;
using Kucoin.Net.Objects.Internal;
using Kucoin.Net.Objects.Models;
using Kucoin.Net.Objects.Models.Futures.Socket;
using Kucoin.Net.Objects.Models.Spot;
using Kucoin.Net.Objects.Models.Spot.Socket;
using Kucoin.Net.Objects.Options;
using Kucoin.Net.Objects.Sockets;
using Kucoin.Net.Objects.Sockets.Queries;
using Kucoin.Net.Objects.Sockets.Subscriptions;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace Kucoin.Net.Clients.SpotApi
{
    /// <inheritdoc cref="IKucoinSocketClientSpotApi" />
    internal partial class KucoinSocketClientSpotApi : SocketApiClient<KucoinEnvironment, KucoinAuthenticationProvider, KucoinCredentials>, IKucoinSocketClientSpotApi
    {
        private readonly Lazy<KucoinSocketClientSpotSharedApi> _sharedApi;

        private readonly KucoinSocketClient _baseClient;

        /// <inheritdoc />
        public new KucoinSocketOptions ClientOptions => (KucoinSocketOptions)base.ClientOptions;

        internal KucoinSocketClientSpotApi(ILoggerFactory? loggerFactory, KucoinSocketClient baseClient, KucoinSocketOptions options)
            : base(loggerFactory, KucoinExchange.Metadata.Id, options.Environment.SpotAddress, options, options.SpotOptions)
        {
            _baseClient = baseClient;

            _sharedApi = new(() => new KucoinSocketClientSpotSharedApi(this));

            RateLimiter = KucoinExchange.RateLimiter.Socket;

            AddSystemSubscription(new KucoinWelcomeSubscription(_logger));
            RegisterPeriodicQuery(
                "Ping",
                TimeSpan.FromSeconds(30), 
                x => new KucoinPingQuery(DateTimeConverter.ConvertToMilliseconds(DateTime.UtcNow).ToString()!),
                (connection, result) =>
                {
                    if (result.Error?.ErrorType == ErrorType.Timeout)
                    {
                        // Ping timeout, reconnect
                        _logger.LogWarning("[Sckt {SocketId}] Ping response timeout, reconnecting", connection.SocketId);
                        _ = connection.TriggerReconnectAsync();
                    }
                });
        }

        protected override IMessageSerializer CreateSerializer() => new SystemTextJsonMessageSerializer(SerializerOptions.WithConverters(KucoinExchange._serializerContext));
        public override ISocketMessageHandler CreateMessageConverter(WebSocketMessageType messageType) => new KucoinSocketSpotMessageHandler();

        /// <inheritdoc />
        protected override KucoinAuthenticationProvider CreateAuthenticationProvider(KucoinCredentials credentials)
            => new KucoinAuthenticationProvider(credentials);
        
        /// <inheritdoc />
        public override string FormatSymbol(string baseAsset, string quoteAsset, TradingMode tradingMode, DateTime? deliverTime = null)
            => KucoinExchange.FormatSymbol(baseAsset, quoteAsset, tradingMode, deliverTime);

        public IKucoinSocketClientSpotApiShared SharedClient => _sharedApi.Value;
        public IKucoinSocketClientSpotSharedApi SharedApi => _sharedApi.Value;

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToTickerUpdatesAsync(string symbol, Action<DataEvent<KucoinStreamTick>> onData, CancellationToken ct = default) => SubscribeToTickerUpdatesAsync(new[] { symbol }, onData, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToTickerUpdatesAsync(IEnumerable<string> symbols, Action<DataEvent<KucoinStreamTick>> onData, CancellationToken ct = default)
        {
            symbols.ValidateNotNull(nameof(symbols));

            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamTick>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Timestamp);

                data.Data.Symbol = data.Symbol!;
                onData.Invoke(
                    new DataEvent<KucoinStreamTick>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Data.Symbol)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });
            var subscription = new KucoinSubscription<KucoinStreamTick>(_logger, this, "/market/ticker", symbols.ToList(), internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToAllTickerUpdatesAsync(Action<DataEvent<KucoinStreamTick>> onData, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamTick>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Timestamp);

                data.Data.Symbol = data.Subject;
                onData.Invoke(
                    new DataEvent<KucoinStreamTick>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Data.Symbol)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });

            var subscription = new KucoinSubscription<KucoinStreamTick>(_logger, this, "/market/ticker:all", null, internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToSnapshotUpdatesAsync(string symbolOrMarket,
            Action<DataEvent<KucoinStreamSnapshot>> onData, CancellationToken ct = default)
            => SubscribeToSnapshotUpdatesAsync(new[] { symbolOrMarket }, onData, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToSnapshotUpdatesAsync(
            IEnumerable<string> symbolOrMarkets, Action<DataEvent<KucoinStreamSnapshot>> onData, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamSnapshotWrapper>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Data.Timestamp);

                onData.Invoke(
                    new DataEvent<KucoinStreamSnapshot>(KucoinExchange.ExchangeName, data.Data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Data.Data.Symbol)
                        .WithDataTimestamp(data.Data.Data.Timestamp, GetTimeOffset())
                    );
            });

            var subscription = new KucoinSubscription<KucoinStreamSnapshotWrapper>(_logger, this, "/market/snapshot", symbolOrMarkets.ToList(), internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToBookTickerUpdatesAsync(string symbol, Action<DataEvent<KucoinStreamBestOffers>> onData, CancellationToken ct = default) => SubscribeToBookTickerUpdatesAsync(new[] { symbol }, onData, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToBookTickerUpdatesAsync(IEnumerable<string> symbols, Action<DataEvent<KucoinStreamBestOffers>> onData, CancellationToken ct = default)
        {
            symbols.ValidateNotNull(nameof(symbols));

            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamBestOffers>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Timestamp);

                onData.Invoke(
                    new DataEvent<KucoinStreamBestOffers>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Symbol)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });

            var subscription = new KucoinSubscription<KucoinStreamBestOffers>(_logger, this, "/spotMarket/level1", symbols.ToList(), internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToAggregatedOrderBookUpdatesAsync(string symbol, Action<DataEvent<KucoinStreamOrderBook>> onData, CancellationToken ct = default) => SubscribeToAggregatedOrderBookUpdatesAsync(new[] { symbol }, onData, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToAggregatedOrderBookUpdatesAsync(IEnumerable<string> symbols, Action<DataEvent<KucoinStreamOrderBook>> onData, CancellationToken ct = default)
        {
            symbols.ValidateNotNull(nameof(symbols));

            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamOrderBook>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Timestamp);

                onData.Invoke(
                    new DataEvent<KucoinStreamOrderBook>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Data.Symbol)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                        .WithSequenceNumber(data.Data.SequenceEnd)
                    );
            });
            var subscription = new KucoinSubscription<KucoinStreamOrderBook>(_logger, this, "/market/level2", symbols.ToList(), internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToTradeUpdatesAsync(string symbol, Action<DataEvent<KucoinStreamMatch>> onData, CancellationToken ct = default) => SubscribeToTradeUpdatesAsync(new[] { symbol }, onData, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToTradeUpdatesAsync(IEnumerable<string> symbols, Action<DataEvent<KucoinStreamMatch>> onData, CancellationToken ct = default)
        {
            symbols.ValidateNotNull(nameof(symbols));

            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamMatch>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Timestamp);

                onData.Invoke(
                    new DataEvent<KucoinStreamMatch>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Data.Symbol)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });

            var subscription = new KucoinSubscription<KucoinStreamMatch>(_logger, this, "/market/match", symbols.ToList(), internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToKlineUpdatesAsync(string symbol, KlineInterval interval, Action<DataEvent<KucoinStreamCandle>> onData, CancellationToken ct = default)
            => SubscribeToKlineUpdatesAsync([symbol], interval, onData, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToKlineUpdatesAsync(IEnumerable<string> symbols, KlineInterval interval, Action<DataEvent<KucoinStreamCandle>> onData, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamCandle>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Timestamp);

                onData.Invoke(
                    new DataEvent<KucoinStreamCandle>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Data.Symbol)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });

            var subscription = new KucoinSubscription<KucoinStreamCandle>(_logger, this, $"/market/candles", symbols.Select(x => $"{x}_{EnumConverter.GetString(interval)}").ToList(), internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderBookUpdatesAsync(string symbol, int limit,
            Action<DataEvent<KucoinStreamOrderBookChanged>> onData, CancellationToken ct = default) =>
            SubscribeToOrderBookUpdatesAsync(new[] { symbol }, limit, onData, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderBookUpdatesAsync(IEnumerable<string> symbols, int limit, Action<DataEvent<KucoinStreamOrderBookChanged>> onData, CancellationToken ct = default)
        {
            limit.ValidateIntValues(nameof(limit), 5, 50);

            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamOrderBookChanged>>((receiveTime, originalData, data) =>
            {
                if (data.Data.Timestamp != null)
                    UpdateTimeOffset(data.Data.Timestamp.Value);

                onData.Invoke(
                    new DataEvent<KucoinStreamOrderBookChanged>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Symbol)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });
            var subscription = new KucoinSubscription<KucoinStreamOrderBookChanged>(_logger, this, $"/spotMarket/level2Depth{limit}", symbols.ToList(), internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToIndexPriceUpdatesAsync(string symbol, Action<DataEvent<KucoinStreamIndicatorPrice>> onData, CancellationToken ct = default) => SubscribeToIndexPriceUpdatesAsync(new string[] { symbol }, onData, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToIndexPriceUpdatesAsync(IEnumerable<string> symbols, Action<DataEvent<KucoinStreamIndicatorPrice>> onData, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamIndicatorPrice>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Timestamp);

                onData.Invoke(
                    new DataEvent<KucoinStreamIndicatorPrice>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Data.Symbol)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });
            var subscription = new KucoinSubscription<KucoinStreamIndicatorPrice>(_logger, this, $"/indicator/index", symbols.ToList(), internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToMarkPriceUpdatesAsync(string symbol, Action<DataEvent<KucoinStreamIndicatorPrice>> onData, CancellationToken ct = default) => SubscribeToMarkPriceUpdatesAsync(new string[] { symbol }, onData, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToMarkPriceUpdatesAsync(IEnumerable<string> symbols, Action<DataEvent<KucoinStreamIndicatorPrice>> onData, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamIndicatorPrice>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Timestamp);

                onData.Invoke(
                    new DataEvent<KucoinStreamIndicatorPrice>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Data.Symbol)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });
            var subscription = new KucoinSubscription<KucoinStreamIndicatorPrice>(_logger, this, $"/indicator/markPrice", symbols.ToList(), internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToCallAuctionOrderBookUpdatesAsync(string symbol, Action<DataEvent<KucoinStreamOrderBook>> onData, CancellationToken ct = default) => SubscribeToCallAuctionOrderBookUpdatesAsync(new string[] { symbol }, onData, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToCallAuctionOrderBookUpdatesAsync(IEnumerable<string> symbols, Action<DataEvent<KucoinStreamOrderBook>> onData, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamOrderBook>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Timestamp);

                onData.Invoke(
                    new DataEvent<KucoinStreamOrderBook>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Symbol)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });
            var subscription = new KucoinSubscription<KucoinStreamOrderBook>(_logger, this, $"/callauction/level2Depth50", symbols.ToList(), internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<WebSocketResult<UpdateSubscription>> SubscribeToCallAuctionInfoUpdatesAsync(string symbol, Action<DataEvent<KucoinCallAuctionInfo>> onData, CancellationToken ct = default) => SubscribeToCallAuctionInfoUpdatesAsync(new string[] { symbol }, onData, ct);

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToCallAuctionInfoUpdatesAsync(IEnumerable<string> symbols, Action<DataEvent<KucoinCallAuctionInfo>> onData, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinCallAuctionInfo>>((receiveTime, originalData, data) =>
            {
                if (data.Data.Timestamp != null)
                    UpdateTimeOffset(data.Data.Timestamp.Value);

                onData.Invoke(
                    new DataEvent<KucoinCallAuctionInfo>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithSymbol(data.Data.Symbol)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });
            var subscription = new KucoinSubscription<KucoinCallAuctionInfo>(_logger, this, $"/callauction/callauctionData", symbols.ToList(), internalHandler, false);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToOrderUpdatesAsync(
            Action<DataEvent<KucoinStreamOrderNewUpdate>>? onNewOrder = null,
            Action<DataEvent<KucoinStreamOrderUpdate>>? onOrderData = null,
            Action<DataEvent<KucoinStreamOrderMatchUpdate>>? onTradeData = null,
            CancellationToken ct = default)
        {
            var subscription = new KucoinOrderSubscription(_logger, this, onNewOrder, onOrderData, onTradeData);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToBalanceUpdatesAsync(Action<DataEvent<KucoinBalanceUpdate>> onBalanceChange, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinBalanceUpdate>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Timestamp);

                onBalanceChange.Invoke(
                    new DataEvent<KucoinBalanceUpdate>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });
            var subscription = new KucoinSubscription<KucoinBalanceUpdate>(_logger, this, "/account/balance", null, internalHandler, true);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToStopOrderUpdatesAsync(Action<DataEvent<KucoinStreamStopOrderUpdateBase>> onData, CancellationToken ct = default)
        {
            var internalHandler = new Action<DateTime, string?, KucoinSocketUpdate<KucoinStreamStopOrderUpdateBase>>((receiveTime, originalData, data) =>
            {
                UpdateTimeOffset(data.Data.Timestamp);

                onData.Invoke(
                    new DataEvent<KucoinStreamStopOrderUpdateBase>(KucoinExchange.ExchangeName, data.Data, receiveTime, originalData)
                        .WithStreamId(data.Topic)
                        .WithSymbol(data.Data.Symbol)
                        .WithUpdateType(SocketUpdateType.Update)
                        .WithDataTimestamp(data.Data.Timestamp, GetTimeOffset())
                    );
            });

            var subscription = new KucoinSubscription<KucoinStreamStopOrderUpdateBase>(_logger, this, "/spotMarket/advancedOrders", null, internalHandler, true);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToIsolatedMarginPositionUpdatesAsync(string symbol, Action<DataEvent<KucoinIsolatedMarginPositionUpdate>> onPositionChange, CancellationToken ct = default)
        {
            var subscription = new KucoinIsolatedMarginPositionSubscription(_logger, this, symbol, onPositionChange);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToMarginPositionUpdatesAsync(Action<DataEvent<KucoinMarginDebtRatioUpdate>> onDebtRatioChange, Action<DataEvent<KucoinMarginPositionStatusUpdate>> onPositionStatusChange, CancellationToken ct = default)
        {
            var subscription = new KucoinMarginPositionSubscription(_logger, this, onDebtRatioChange, onPositionStatusChange);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToMarginOrderUpdatesAsync(string symbol, Action<DataEvent<KucoinMarginOrderUpdate>>? onOrderPlaced = null, Action<DataEvent<KucoinMarginOrderUpdate>>? onOrderUpdate = null, Action<DataEvent<KucoinMarginOrderDoneUpdate>>? onOrderDone = null, CancellationToken ct = default)
        {
            var subscription = new KucoinMarginOrderSubscription(_logger, this, symbol, onOrderPlaced, onOrderUpdate, onOrderDone);
            return await SubscribeAsync("spot", subscription, ct).ConfigureAwait(false);
        }

        /// <inheritdoc />
        protected override async Task<CallResult<string?>> GetConnectionUrlAsync(string address, bool authenticated)
        {
            if (ClientOptions.Environment.Name == "UnitTesting")
                return CallResult.Ok<string?>("wss://ws-api-spot.kucoin.com");

            using (var restClient = new KucoinRestClient((options) =>
            {
                options.ApiCredentials = ApiCredentials;
                options.Environment = ClientOptions.Environment;
                options.Proxy = ClientOptions.Proxy;
            }))
            {
                HttpResult<KucoinToken> tokenResult;
                if (authenticated)
                    tokenResult = await ((KucoinRestClientSpotApiAccount)restClient.SpotApi.Account).GetWebsocketTokenPrivateAsync().ConfigureAwait(false);
                else
                    tokenResult = await ((KucoinRestClientSpotApiAccount)restClient.SpotApi.Account).GetWebsocketTokenPublicAsync().ConfigureAwait(false);
                if (!tokenResult.Success)
                    return CallResult.Fail<string?>(tokenResult.Error);

                return CallResult.Ok<string?>(tokenResult.Data.Servers.First().Endpoint + "?token=" + tokenResult.Data.Token);
            }
        }

        /// <inheritdoc />
        protected override async Task<Uri?> GetReconnectUriAsync(ISocketConnection connection)
        {
            var result = await GetConnectionUrlAsync(connection.ConnectionUri.ToString(), connection.HasAuthenticatedSubscription).ConfigureAwait(false);
            if (!result.Success)
                return null;

            return new Uri(result.Data!);
        }

        protected override async Task<CallResult<SocketConnection>> GetSocketConnection(
           string address,
           bool authenticated,
           bool dedicatedRequestConnection,
           CancellationToken ct,
           IMessageProcessor? processor,
           string? topic = null,
           int individualSubscriptionCount = 1)
        {
            // address is either spot or futures
            var connection = _socketConnections.Values.Where(x => x.Tag == address && x.Authenticated == authenticated)
                    .OrderBy(s => s.UserSubscriptionCount)
                    .FirstOrDefault();

            bool maxConnectionsReached = _socketConnections.Count >= (ApiOptions.MaxSocketConnections ?? ClientOptions.MaxSocketConnections);
            if (connection != null)
            {
                bool lessThanBatchSubCombineTarget = connection.UserSubscriptionCount < ClientOptions.SocketSubscriptionsCombineTarget;
                bool lessThanIndividualSubCombineTarget = connection.Subscriptions.Sum(x => x.IndividualSubscriptionCount) < ClientOptions.SocketIndividualSubscriptionCombineTarget;

                if ((lessThanBatchSubCombineTarget && lessThanIndividualSubCombineTarget)
                    || maxConnectionsReached)
                {
                    // Use existing socket if it has less than target connections OR it has the least connections and we can't make new
                    // If there is a max subscriptions per connection limit also only use existing if the new subscription doesn't go over the limit
                    if (MaxIndividualSubscriptionsPerConnection == null)
                        return CallResult.Ok(connection);

                    var currentCount = connection.Subscriptions.Sum(x => x.IndividualSubscriptionCount);
                    if (currentCount + individualSubscriptionCount <= MaxIndividualSubscriptionsPerConnection)
                        return CallResult.Ok(connection);
                }
            }

            var result = await base.GetSocketConnection(address, authenticated, dedicatedRequestConnection, ct, processor, topic, individualSubscriptionCount).ConfigureAwait(false);
            if (result.Success)
                result.Data.Tag = address;
            return result;
        }
    }
}
