using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Converters.MessageParsing;
using CryptoExchange.Net.Converters.MessageParsing.DynamicConverters;
using CryptoExchange.Net.Interfaces;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.SharedApis;
using Kucoin.Net.Clients.MessageHandlers;
using Kucoin.Net.Interfaces.Clients.FuturesApi;
using Kucoin.Net.Objects.Internal;
using Kucoin.Net.Objects.Options;
using Microsoft.Extensions.Logging;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace Kucoin.Net.Clients.FuturesApi
{
    /// <inheritdoc cref="IKucoinRestClientFuturesApi" />
    internal partial class KucoinRestClientFuturesApi : RestApiClient<KucoinEnvironment, KucoinAuthenticationProvider, KucoinCredentials>, IKucoinRestClientFuturesApi
    {
        private readonly Lazy<KucoinRestClientFuturesSharedApi> _sharedApi;

        private readonly KucoinRestClient _baseClient;
        private readonly KucoinRestOptions _options;
        protected override ErrorMapping ErrorMapping => KucoinErrors.FuturesErrors;
        protected override IRestMessageHandler MessageHandler { get; } = new KucoinRestMessageHandler(KucoinErrors.FuturesErrors);

        /// <inheritdoc />
        public string ExchangeName => "Kucoin";

        /// <inheritdoc />
        public IKucoinRestClientFuturesApiAccount Account { get; }

        /// <inheritdoc />
        public IKucoinRestClientFuturesApiExchangeData ExchangeData { get; }

        /// <inheritdoc />
        public IKucoinRestClientFuturesApiTrading Trading { get; }

        internal KucoinRestClientFuturesApi(ILoggerFactory? loggerFactory, HttpClient? httpClient, KucoinRestClient baseClient, KucoinRestOptions options)
            : base(loggerFactory, KucoinExchange.Metadata.Id, httpClient, options.Environment.FuturesAddress, options, options.FuturesOptions)
        {
            _baseClient = baseClient;
            _options = options;

            Account = new KucoinRestClientFuturesApiAccount(this);
            ExchangeData = new KucoinRestClientFuturesApiExchangeData(this);
            Trading = new KucoinRestClientFuturesApiTrading(this);

            _sharedApi = new(() => new KucoinRestClientFuturesSharedApi(this));

            ParameterPositions[HttpMethod.Delete] = HttpMethodParameterPosition.InUri;

            if (options.Environment.Name == KucoinEnvironment.Australia.Name)
                StandardRequestHeaders.Add("X-SITE-TYPE", "australia");
        }

        protected override IMessageSerializer CreateSerializer() => new SystemTextJsonMessageSerializer(SerializerOptions.WithConverters(KucoinExchange._serializerContext));

        /// <inheritdoc />
        protected override KucoinAuthenticationProvider CreateAuthenticationProvider(KucoinCredentials credentials)
            => new KucoinAuthenticationProvider(credentials);

        /// <inheritdoc />
        public override string FormatSymbol(string baseAsset, string quoteAsset, TradingMode tradingMode, DateTime? deliverTime = null)
            => KucoinExchange.FormatSymbol(baseAsset, quoteAsset, tradingMode, deliverTime);

        internal async Task<HttpResult> SendAsync(RequestDefinition definition, Parameters? parameters, CancellationToken cancellationToken, int? weight = null)
        {
            var result = await base.SendAsync<KucoinResult>(definition, parameters, cancellationToken, null, weight).ConfigureAwait(false);
            if (!result.Success)
                return HttpResult.Fail(result);

            if (result.Data.Code != 200000 && result.Data.Code != 200)
                return HttpResult.Fail(result, new ServerError(result.Data.Code, GetErrorInfo(result.Data.Code, result.Data.Message)));

            return HttpResult.Ok(result);
        }

        internal async Task<HttpResult<T>> SendAsync<T>(RequestDefinition definition, Parameters? parameters, CancellationToken cancellationToken, int? weight = null)
        {
            var result = await base.SendAsync<KucoinResult<T>>(definition, parameters, cancellationToken, null, weight).ConfigureAwait(false);
            if (!result.Success)
                return HttpResult.Fail<T>(result);

            if (result.Data.Code != 200000 && result.Data.Code != 200)
                return HttpResult.Fail<T>(result, new ServerError(result.Data.Code, GetErrorInfo(result.Data.Code, result.Data.Message)));

            return HttpResult.Ok(result, result.Data.Data);
        }

        /// <inheritdoc />
        protected override Task<HttpResult<DateTime>> GetServerTimestampAsync()
            => ExchangeData.GetServerTimeAsync();

        public IKucoinRestClientFuturesApiShared SharedClient => _sharedApi.Value;
        public IKucoinRestClientFuturesSharedApi SharedApi => _sharedApi.Value;
    }
}
