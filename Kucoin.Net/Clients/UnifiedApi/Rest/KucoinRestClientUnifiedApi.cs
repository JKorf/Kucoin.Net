using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.Clients;
using CryptoExchange.Net.Converters.MessageParsing;
using CryptoExchange.Net.Converters.MessageParsing.DynamicConverters;
using CryptoExchange.Net.Interfaces;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Errors;
using CryptoExchange.Net.SharedApis;
using Kucoin.Net.Clients.MessageHandlers;
using Kucoin.Net.Interfaces.Clients.SpotApi;
using Kucoin.Net.Interfaces.Clients.UnifiedApi;
using Kucoin.Net.Objects.Internal;
using Kucoin.Net.Objects.Options;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace Kucoin.Net.Clients.UnifiedApi
{
    /// <inheritdoc cref="IKucoinRestClientUnifiedApi" />
    internal partial class KucoinRestClientUnifiedApi : RestApiClient<KucoinEnvironment, KucoinUnifiedAuthenticationProvider, KucoinCredentials>, IKucoinRestClientUnifiedApi
    {
        private readonly Lazy<KucoinRestClientUnifiedSharedApi> _sharedApi;

        private KucoinRestClient _baseClient;
        protected override ErrorMapping ErrorMapping => KucoinErrors.SpotErrors;
        protected override IRestMessageHandler MessageHandler { get; } = new KucoinRestMessageHandler(KucoinErrors.SpotErrors);

        internal new KucoinRestOptions ClientOptions => (KucoinRestOptions)base.ClientOptions;

        /// <inheritdoc />
        public string ExchangeName => "Kucoin";

        /// <inheritdoc />
        public IKucoinRestClientUnifiedApiAccount Account { get; }
        /// <inheritdoc />
        public IKucoinRestClientUnifiedApiExchangeData ExchangeData { get; }
        /// <inheritdoc />
        public IKucoinRestClientUnifiedApiTrading Trading { get; }

        internal KucoinRestClientUnifiedApi(ILoggerFactory? loggerFactory, HttpClient? httpClient, KucoinRestClient baseClient, KucoinRestOptions options)
            : base(loggerFactory, KucoinExchange.Metadata.Id, httpClient, options.Environment.UnifiedRestAddress, options, options.UnifiedOptions)
        {
            _baseClient = baseClient;

            Account = new KucoinRestClientUnifiedApiAccount(this);
            ExchangeData = new KucoinRestClientUnifiedApiExchangeData(this);
            Trading = new KucoinRestClientUnifiedApiTrading(_logger, this);

            ParameterPositions[HttpMethod.Delete] = HttpMethodParameterPosition.InUri;

            _sharedApi = new(() => new KucoinRestClientUnifiedSharedApi(this));

            if (options.Environment.Name == KucoinEnvironment.Australia.Name)
                StandardRequestHeaders.Add("X-SITE-TYPE", "australia");
        }

        protected override IMessageSerializer CreateSerializer() => new SystemTextJsonMessageSerializer(SerializerOptions.WithConverters(KucoinExchange._serializerContext));

        /// <inheritdoc />
        protected override KucoinUnifiedAuthenticationProvider CreateAuthenticationProvider(KucoinCredentials credentials)
            => new KucoinUnifiedAuthenticationProvider(credentials);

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
            => _baseClient.SpotApi.ExchangeData.GetServerTimeAsync();

        public IKucoinRestClientUnifiedSharedApi SharedApi => _sharedApi.Value;
    }
}
