# ![.Kucoin.Net](https://github.com/JKorf/Kucoin.Net/blob/master/Kucoin.Net/Icon/icon.png?raw=true) Kucoin.Net

[![.NET](https://img.shields.io/github/actions/workflow/status/JKorf/Kucoin.Net/dotnet.yml?style=for-the-badge)](https://github.com/JKorf/Kucoin.Net/actions/workflows/dotnet.yml) ![License](https://img.shields.io/github/license/JKorf/Kucoin.Net?style=for-the-badge)
![Since](https://img.shields.io/badge/since-2019-brightgreen?style=for-the-badge)

[![Docs](https://img.shields.io/badge/Docs-Kucoin.Net-1b7f50?style=for-the-badge)](https://cryptoexchange.jkorf.dev/docs/exchange-clients?library=Kucoin.Net)

Kucoin.Net is a strongly typed client library for accessing the [Kucoin REST and Websocket API](https://www.kucoin.com/docs/beginners/introduction).
## Features
* Response data is mapped to descriptive models
* Input parameters and response values are mapped to discriptive enum values where possible
* High performance
* Automatic websocket (re)connection management 
* Client side rate limiting 
* Client side order book implementation
* Support for managing different accounts
* Extensive logging
* Support for different environments (production, testnet)
* Easy integration with other exchange client based on the CryptoExchange.Net base library
* Native AOT support

## Documentation

The [Kucoin.Net documentation](https://cryptoexchange.jkorf.dev/docs/exchange-clients?library=Kucoin.Net) is the main resource for installing, configuring, and using the library.

| Resource | Description |
|--|--|
| [Client guide](https://cryptoexchange.jkorf.dev/docs/exchange-clients?library=Kucoin.Net) | Installation, REST and WebSocket clients, authentication, dependency injection, error handling, and advanced features |
| [Examples](https://cryptoexchange.jkorf.dev/docs/exchange-clients/examples?library=Kucoin.Net) | Common REST and WebSocket operations |
| [API reference](https://cryptoexchange.jkorf.dev/docs/exchange-clients/reference?library=Kucoin.Net) | Client interfaces, methods, and properties |
| [Shared API guide](https://cryptoexchange.jkorf.dev/docs/shared-api) | Common interfaces and models for working with multiple exchanges |

## Supported Frameworks
The library is targeting both `.NET Standard 2.0` and `.NET Standard 2.1` for optimal compatibility, as well as the latest dotnet versions to use the latest framework features.

|.NET implementation|Version Support|
|--|--|
|.NET Core|`2.0` and higher|
|.NET Framework|`4.6.1` and higher|
|Mono|`5.4` and higher|
|Xamarin.iOS|`10.14` and higher|
|Xamarin.Android|`8.0` and higher|
|UWP|`10.0.16299` and higher|
|Unity|`2018.1` and higher|

## Install the library

### NuGet 
[![NuGet version](https://img.shields.io/nuget/v/Kucoin.net.svg?style=for-the-badge)](https://www.nuget.org/packages/Kucoin.Net)  [![Nuget downloads](https://img.shields.io/nuget/dt/Kucoin.Net.svg?style=for-the-badge)](https://www.nuget.org/packages/Kucoin.Net)

	dotnet add package Kucoin.Net
	
### GitHub packages
Kucoin.Net is available on [GitHub packages](https://github.com/JKorf/Kucoin.Net/pkgs/nuget/Kucoin.Net). You'll need to add `https://nuget.pkg.github.com/JKorf/index.json` as a NuGet package source.

### Download release
[![GitHub Release](https://img.shields.io/github/v/release/JKorf/Kucoin.Net?style=for-the-badge&label=GitHub)](https://github.com/JKorf/Kucoin.Net/releases)

The NuGet package files are added along side the source with the latest GitHub release which can found [here](https://github.com/JKorf/Kucoin.Net/releases).

## How to use
*Basic request:*  

```csharp
// Get the ETH/USDT ticker via rest request
var restClient = new KucoinRestClient();
var tickerResult = await restClient.SpotApi.ExchangeData.GetTickerAsync("ETH-USDT");
var lastPrice = tickerResult.Data.LastPrice;
```

*Place order:*
```csharp
var restClient = new KucoinRestClient(opts => {
	opts.ApiCredentials = new KucoinCredentials("APIKEY", "APISECRET");
});

// Place Limit order to go long for 0.1 ETH at 2000
var orderResult = await restClient.FuturesApi.Trading.PlaceOrderAsync(
    "ETHUSDTM",
    OrderSide.Buy,
    NewOrderType.Limit,
    quantity: 10,
    price: 2000,
    positionSide: PositionSide.Long
    );
```

*WebSocket subscription:*
```csharp
// Subscribe to ETH/USDT ticker updates via the websocket API
var socketClient = new KucoinSocketClient();
var tickerSubscriptionResult = socketClient.SpotApi.SubscribeToTickerUpdatesAsync("ETH-USDT", (update) =>
{
	var lastPrice = update.Data.LastPrice;
});
```

For more examples and explanations, continue with the [Kucoin.Net documentation](https://cryptoexchange.jkorf.dev/docs/exchange-clients?library=Kucoin.Net) or browse the [compilable repository examples](https://github.com/JKorf/Kucoin.Net/tree/master/Examples).

## AI / LLM documentation

- [Consumer skill](.claude/skills/kucoin-net/SKILL.md): library usage and API references.
- [Repository development](AGENTS.md): implementation and validation instructions.
- [Documentation index](llms.txt): local discovery links.
- [Compilable examples](Examples/ai-friendly/): complete consumer programs.

## Shared / unified API

The CryptoExchange.Net [Shared API V2](https://cryptoexchange.jkorf.dev/docs/shared-api) provides exchange-agnostic interfaces and models for common operations such as retrieving tickers, order books and balances, placing orders, and subscribing to market updates.

V2 uses a strict interface per capability. The `SharedApi` property on each Kucoin API surface therefore exposes only the operations or subscriptions that surface actually supports. `IKucoinSharedApiClient` groups the `SpotRest`, `FuturesRest`, `SpotSocket`, and `FuturesSocket` surfaces for dependency injection and runtime capability lookup.

### Access a strict capability

```csharp
using CryptoExchange.Net.SharedApis;
using Kucoin.Net.Clients;

using var restClient = new KucoinRestClient();
IGetTickerRest tickerClient = restClient.SpotApi.SharedApi;

var symbol = new SharedSymbol(TradingMode.Spot, "ETH", "USDT");
var result = await tickerClient.GetTickerAsync(
    new GetTickerRequest(symbol));

if (!result.Success)
{
    Console.WriteLine(result.Error);
    return;
}

Console.WriteLine(result.Data.LastPrice);
```

The request and response models belong to `CryptoExchange.Net.SharedApis`, so the same operation can accept another exchange's `IGetTickerRest` implementation. When using dependency injection, inject `IKucoinSharedApiClient` to access all Kucoin Shared API surfaces or inject a capability such as `IGetTickerRest` directly. Use `GetCapability` on the aggregate when the operation, transport, or trading mode is selected at runtime.

## CryptoExchange.Net
Kucoin.Net is based on the [CryptoExchange.Net](https://github.com/JKorf/CryptoExchange.Net) base library. Other exchange API implementations based on the CryptoExchange.Net base library are available and follow the same logic.

CryptoExchange.Net also provides [shared access to different exchange APIs](https://cryptoexchange.jkorf.dev/docs/shared-api).

|Exchange|Repository|Nuget|
|--|--|--|
|Aster|[JKorf/Aster.Net](https://github.com/JKorf/Aster.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.Aster.net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.Aster.Net)|
|Binance|[JKorf/Binance.Net](https://github.com/JKorf/Binance.Net)|[![Nuget version](https://img.shields.io/nuget/v/Binance.net.svg?style=flat-square)](https://www.nuget.org/packages/Binance.Net)|
|BingX|[JKorf/BingX.Net](https://github.com/JKorf/BingX.Net)|[![Nuget version](https://img.shields.io/nuget/v/JK.BingX.net.svg?style=flat-square)](https://www.nuget.org/packages/JK.BingX.Net)|
|Bitfinex|[JKorf/Bitfinex.Net](https://github.com/JKorf/Bitfinex.Net)|[![Nuget version](https://img.shields.io/nuget/v/Bitfinex.net.svg?style=flat-square)](https://www.nuget.org/packages/Bitfinex.Net)|
|Bitget|[JKorf/Bitget.Net](https://github.com/JKorf/Bitget.Net)|[![Nuget version](https://img.shields.io/nuget/v/JK.Bitget.net.svg?style=flat-square)](https://www.nuget.org/packages/JK.Bitget.Net)|
|Bitstamp|[JKorf/Bitstamp.Net](https://github.com/JKorf/Bitstamp.Net)|[![Nuget version](https://img.shields.io/nuget/v/Bitstamp.Net.svg?style=flat-square)](https://www.nuget.org/packages/Bitstamp.Net)|
|Bitunix|[JKorf/Bitunix.Net](https://github.com/JKorf/Bitunix.Net)|[![Nuget version](https://img.shields.io/nuget/v/Bitunix.Net.svg?style=flat-square)](https://www.nuget.org/packages/Bitunix.Net)|
|Bitvavo|[JKorf/Bitvavo.Net](https://github.com/JKorf/Bitvavo.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.Bitvavo.Net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.Bitvavo.Net)|
|BloFin|[JKorf/BloFin.Net](https://github.com/JKorf/BloFin.Net)|[![Nuget version](https://img.shields.io/nuget/v/BloFin.net.svg?style=flat-square)](https://www.nuget.org/packages/BloFin.Net)|
|Bybit|[JKorf/Bybit.Net](https://github.com/JKorf/Bybit.Net)|[![Nuget version](https://img.shields.io/nuget/v/Bybit.net.svg?style=flat-square)](https://www.nuget.org/packages/Bybit.Net)|
|Coinbase|[JKorf/Coinbase.Net](https://github.com/JKorf/Coinbase.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.Coinbase.Net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.Coinbase.Net)|
|CoinGecko|[JKorf/CoinGecko.Net](https://github.com/JKorf/CoinGecko.Net)|[![Nuget version](https://img.shields.io/nuget/v/CoinGecko.net.svg?style=flat-square)](https://www.nuget.org/packages/CoinGecko.Net)|
|CoinW|[JKorf/CoinW.Net](https://github.com/JKorf/CoinW.Net)|[![Nuget version](https://img.shields.io/nuget/v/CoinW.net.svg?style=flat-square)](https://www.nuget.org/packages/CoinW.Net)|
|Crypto.com|[JKorf/CryptoCom.Net](https://github.com/JKorf/CryptoCom.Net)|[![Nuget version](https://img.shields.io/nuget/v/CryptoCom.net.svg?style=flat-square)](https://www.nuget.org/packages/CryptoCom.Net)|
|DeepCoin|[JKorf/DeepCoin.Net](https://github.com/JKorf/DeepCoin.Net)|[![Nuget version](https://img.shields.io/nuget/v/DeepCoin.net.svg?style=flat-square)](https://www.nuget.org/packages/DeepCoin.Net)|
|Gate.io|[JKorf/GateIo.Net](https://github.com/JKorf/GateIo.Net)|[![Nuget version](https://img.shields.io/nuget/v/GateIo.net.svg?style=flat-square)](https://www.nuget.org/packages/GateIo.Net)|
|HTX|[JKorf/HTX.Net](https://github.com/JKorf/HTX.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.HTX.Net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.HTX.Net)|
|HyperLiquid|[JKorf/HyperLiquid.Net](https://github.com/JKorf/HyperLiquid.Net)|[![Nuget version](https://img.shields.io/nuget/v/HyperLiquid.Net.svg?style=flat-square)](https://www.nuget.org/packages/HyperLiquid.Net)|
|Kraken|[JKorf/Kraken.Net](https://github.com/JKorf/Kraken.Net)|[![Nuget version](https://img.shields.io/nuget/v/KrakenExchange.net.svg?style=flat-square)](https://www.nuget.org/packages/KrakenExchange.Net)|
|LBank|[JKorf/LBank.Net](https://github.com/JKorf/LBank.Net)|[![Nuget version](https://img.shields.io/nuget/v/LBank.net.svg?style=flat-square)](https://www.nuget.org/packages/LBank.Net)|
|Lighter|[JKorf/Lighter.Net](https://github.com/JKorf/Lighter.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.Lighter.net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.Lighter.Net)|
|Mexc|[JKorf/Mexc.Net](https://github.com/JKorf/Mexc.Net)|[![Nuget version](https://img.shields.io/nuget/v/JK.Mexc.net.svg?style=flat-square)](https://www.nuget.org/packages/JK.Mexc.Net)|
|OKX|[JKorf/OKX.Net](https://github.com/JKorf/OKX.Net)|[![Nuget version](https://img.shields.io/nuget/v/JK.OKX.net.svg?style=flat-square)](https://www.nuget.org/packages/JK.OKX.Net)|
|Pionex|[JKorf/Pionex.Net](https://github.com/JKorf/Pionex.Net)|[![Nuget version](https://img.shields.io/nuget/v/Pionex.net.svg?style=flat-square)](https://www.nuget.org/packages/Pionex.Net)|
|Polymarket|[JKorf/Polymarket.Net](https://github.com/JKorf/Polymarket.Net)|[![Nuget version](https://img.shields.io/nuget/v/Polymarket.net.svg?style=flat-square)](https://www.nuget.org/packages/Polymarket.Net)|
|Tapbit|[JKorf/Tapbit.Net](https://github.com/JKorf/Tapbit.Net)|[![Nuget version](https://img.shields.io/nuget/v/Tapbit.net.svg?style=flat-square)](https://www.nuget.org/packages/Tapbit.Net)|
|Toobit|[JKorf/Toobit.Net](https://github.com/JKorf/Toobit.Net)|[![Nuget version](https://img.shields.io/nuget/v/Toobit.net.svg?style=flat-square)](https://www.nuget.org/packages/Toobit.Net)|
|Upbit|[JKorf/Upbit.Net](https://github.com/JKorf/Upbit.Net)|[![Nuget version](https://img.shields.io/nuget/v/JKorf.Upbit.net.svg?style=flat-square)](https://www.nuget.org/packages/JKorf.Upbit.Net)|
|Weex|[JKorf/Weex.Net](https://github.com/JKorf/Weex.Net)|[![Nuget version](https://img.shields.io/nuget/v/Weex.net.svg?style=flat-square)](https://www.nuget.org/packages/Weex.Net)|
|WhiteBit|[JKorf/WhiteBit.Net](https://github.com/JKorf/WhiteBit.Net)|[![Nuget version](https://img.shields.io/nuget/v/WhiteBit.net.svg?style=flat-square)](https://www.nuget.org/packages/WhiteBit.Net)|
|XT|[JKorf/XT.Net](https://github.com/JKorf/XT.Net)|[![Nuget version](https://img.shields.io/nuget/v/XT.net.svg?style=flat-square)](https://www.nuget.org/packages/XT.Net)|

## Discord
[![Nuget version](https://img.shields.io/discord/847020490588422145?style=for-the-badge)](https://discord.gg/MSpeEtSY8t)  
A Discord server is available [here](https://discord.gg/MSpeEtSY8t). Feel free to join for discussion and/or questions around the CryptoExchange.Net and implementation libraries.

## Supported functionality

### Rest Api
|API|Supported|Location|
|--|--:|--|
|Account Basic Info|✓|`restClient.SpotApi.Account` / `restClient.FuturesApi.Account`|
|Account Sub-Account|✓|`restClient.SpotApi.SubAccount`|
|Funding Overview|✓|`restClient.SpotApi.Account`|
|Funding Deposit|✓|`restClient.SpotApi.Account`|
|Funding Withdrawal|✓|`restClient.SpotApi.Account`|
|Funding Transfer|✓|`restClient.SpotApi.Account`|
|Funding Trade Fee|✓|`restClient.SpotApi.Account`|
|Spot Trading Market Data|✓|`restClient.SpotApi.ExchangeData`|
|Spot Trading HF Trade|✓|`restClient.SpotApi.ProAccount`|
|Spot Trading Orders|✓|`restClient.SpotApi.Trading`|
|Spot Trading Fills|✓|`restClient.SpotApi.Trading`|
|Spot Trading Stop Order|✓|`restClient.SpotApi.Trading`|
|Margin Trading Margin HF Trade|X||
|Margin Trading Margin Orders|✓|`restClient.SpotApi.Trading`|
|Margin Trading Margin Info|✓|`restClient.SpotApi.ExchangeData`|
|Margin Trading Isolated Margin|✓|`restClient.SpotApi.ExchangeData` / `restClient.SpotApi.Account`|
|Margin Trading Margin Trading(V3)|✓|`restClient.SpotApi.Margin`|
|Margin Trading Lending Market(V3)|✓|`restClient.SpotApi.Margin`|
|Futures Trading Market Data|✓|`restClient.FuturesApi.ExchangeData`|
|Futures Trading Orders|✓|`restClient.FuturesApi.Trading`|
|Futures Trading Fills|✓|`restClient.FuturesApi.Trading`|
|Futures Trading Positions|✓|`restClient.FuturesApi.Acount` / `restClient.FuturesApi.Trading`|
|Futures Trading Risk Limit|✓|`restClient.FuturesApi.Acount`|
|Futures Trading Funding Fees|✓|`restClient.FuturesApi.ExchangeData`|

### Websocket Api
|API|Supported|Location|
|--|--:|--|
|Spot Public|✓|`socketClient.SpotApi`|
|Spot Private|✓|`socketClient.SpotApi`|
|Margin Public|✓|`socketClient.SpotApi`|
|Margin Private|✓|`socketClient.SpotApi`|
|Futures Public|✓|`socketClient.FuturesApi`|
|Futures Private|✓|`socketClient.FuturesApi`|

## Support the project
Any support is greatly appreciated.

### Referal
If you do not yet have an account please consider using this referal link to sign up:  
[Link](https://www.kucoin.com/r/rf/QBS4FPED)

### Donate
Make a one time donation in a crypto currency of your choice. If you prefer to donate in a different currency or network send me a message.
   
**USDT (TRX)**  TKigKeJPXZYyMVDgMyXxMf17MWYia92Rjd

### Sponsor
Alternatively, sponsor me on Github using [Github Sponsors](https://github.com/sponsors/JKorf). 

## Disclaimer

Kucoin.Net is developed with care, and efforts are made to address issues as they’re discovered. Bugs can still occur. To the extent permitted by applicable law, no responsibility is accepted for any loss of funds arising from use of the library.

Kucoin.Net may include a default client reference on supported order requests. KuCoin may use this reference to provide compensation that supports ongoing development and maintenance. The reference serves as attribution at no additional cost to you.

## Release notes
* Version 9.13.0 - 23 Dec 2026
    * Added missing UnifiedBusinessType values
    * Fixed GetAccountLedgerAsync deserialization for classic accounts 
    * Fixed GetOrderAsync and CancelOrderAsync request definition caching

* Version 9.12.0 - 17 Dec 2026
    * Updated CryptoExchange.Net to v13.9.0
    * Updated Shared API implementations to Lazy to reduce overhead when not used
    * Added SellLimit, BuyLimit, X and Y to KucoinAllTick model

* Version 9.11.0 - 08 Dec 2026
    * Updated CryptoExchange.Net to v13.6.0
    * Added KucoinClientOrderBookFactory and IClientOrderBookFactory DI service
    * Added small asset conversion endpoints to UnifiedApi.Account
    * Updated default Shared API order book limits to the max available limit
    * Removed DisableUnifiedProductionWarning client option
    * Fixed some Shared API order book limit config
    * Fixed spot snapshot deserialization when a market change window has no trades

* Version 9.10.0 - 27 Nov 2026
    * Updated CryptoExchange.Net to v13.4.0
    * Fixed UnifiedApi websocket message filtering

* Version 9.9.0 - 17 Nov 2026
    * Updated CryptoExchange.Net to v13.3.0
    * Added LiquidationPrice, LiquidationAmount properties to KucoinPositionHistoryItem
    * Added PositionSide property to KucoinStreamFuturesOrderUpdate
    * Added Liquidation enum value to OrderType
    * Added socketClient.UnifiedApi.SubscribeToFundingSettlementUpdatesAsync subscription
    * Updated Unified API GetOrderBookAsync weight and update to public
    * Updated SubAccountTransfer mapping to include SUB_TRANSFER value
    * Removed deprecated lending endpoints

* Version 9.8.0 - 13 Oct 2026
    * Updated CryptoExchange.Net to v13.2.0
    * Added Shared API implementation for the Unified API
    * Added UnifiedRest and UnifiedSocket to (I)KucoinSharedApiClient
    * Added ApiVersion selector to SharedApi client options, defaults to Classic
    * Added UnifiedOptions to KucoinSocketOptions
    * Added restClient.UnifiedApi.Account.GetDepositHistoryAsync endpoint
    * Added restClient.UnifiedApi.Account.GetWithdrawalHistoryAsync endpoint
    * Moved restClient.UnifiedApi.ExchangeData.GetPositionTiersAsync endpoint from Trading to ExchangeData
    * Added Contracts value to QuantityUnit Enum
    * Added AutoDeleverage to KucoinUaPositionUpdate model
    * Added ClientOrderId, TradeType to KucoinUaUserTradeUpdate model
    * Added UnifiedSocketPrivateTradeAddress to KucoinApiAddresses and KucoinEnvironment for WebSocket trade operations
    * Updated ProductType Enum values
    * Updated Unified API endpoints different Enum types for account/product types to ProductType Enum
    * Updated restClient.UnifiedApi.Trading.GetUserTradesAsync orderId type from long to string
    * Updated KucoinFuturesSymbol model
    * Updated KucoinUaLeverageUpdate model
    * Removed Unified API Enum parameters where Unified is only supported
    * Removed deprecated restClient.UnifiedApi.ExchangeData.GetCrossMarginSymbolsAsync, GetIsolatedMarginSymbolsAsync, GetCrossMarginConfigAsync endpoints
    * Removed deprecated restClient.UnifiedApi.Trading.SetDcpAsync, GetDcpAsync endpoints
    * Removed Unified API production warning
    * Fixed sizeUnit default value in Unified API PlaceOrder methods

* Version 9.7.0 - 30 Sep 2026
    * Updated CryptoExchange.Net to V13.1.0
    * Added withdrawType, isInner parameters to UTA GetWithdrawalQuotasAsync, updated response model
    * Added UTA EditOrderAsync endpoint
    * Added tradeType parameter to UTA GetUserTradesAsync endpoint
    * Added UTA SubscribeToFundingFeeUpdatesAsync overload accepting multiple symbols, added LastFundingRate to update model
    * Added UTA SubscribeToFundingFeeUpdatesAsync overload without symbol parameter for all symbols
    * Added Pnl to KucoinUaUserTrade and KucoinUaUserTradeUpdate models, made Tax nullable
    * Added AssetClass, SubMarketType to KucoinContract model
    * Updated Shared API GetFuturesSymbolsAsync asset type mapping
    * Updated UTA GetFundingRateAsync to GetFundingRatesAsync, updated response model
    * Updated KucoinUaAsset model
    * Updated UTA GetFiatPricesAsync base parameter to required
    * Updated UTA GetSpotSymbolsAsync, GetFuturesSymbolsAsync response models and enums
    * Updated UTA rate limits
    * Updated UTA endpoints to V2
    * Renamed Hold to Locked in KucoinUaSubAccountBalance model
    * Renamed To to ToAccountType and NetworkId to Network in KucoinUaDepositAddress model
    * Fixed side and orderType parameter serialization UTA trading

* Version 9.6.0 - 24 Sep 2026
    * Updated CryptoExchange.Net to v13.0.0
    * Shared APIs
      * Added SharedApi V2 support
      * Added `.SharedApi` property to clients
      * Added `(I)KucoinSharedApiClient` containing all V2 SharedApi references
      * Added `SharedApi` to `KucoinOptions` to provide SharedApi related options
      * See https://cryptoexchange.jkorf.dev/docs/shared-api?sharedApiVersion=v2 for more info about the V2 update and https://github.com/JKorf/CryptoExchange.Net/blob/master/docs/SHARED_API_V2_MIGRATION.md for migrating from V1
      * SharedApi V1 will still be supported 
    * Rate limiting
      * Added rate limit admission callback to client options to allow rate limit admission ruling on request definition
      * Added `WithRateLimitAdmissionAsync` to client to allow rate limit admission ruling on a specific request
      * Update rate limit safety margin logic
      * Fixed some rate limit calculation issues
    * Request coalescing
      * Sending identical public GET requests on the same client at the same time will only send a single request to the server and use the same response
      * Coalescing is enabled by default and can be disabled with the `RequestCoalescingEnabled` client option
    * Fixed proxy setting not being used for internal REST requests

* Version 9.5.0 - 21 Aug 2026
    * Updated to CryptoExchange.Net v12.5.0
    * Added LastFundingRate to KucoinContract model
    * Added MakerFeePercentage, TakerFeePercentage, MaxLongLeverage, TakerFeePercentage, MaxLongLeverage, MaxShortLeverage, UpperFundingCap, LowerFundingCap, LowerPriceLimitPercentage, UpperPriceLimitPercentage to SharedFuturesSymbol mapping

* Version 9.4.0 - 14 Aug 2026
    * Added restClient.UnifiedApi.ExchangeData.GetCallAuctionInfoAsync GetInterestRateIndexAsync and GetPlatformStatsAsync
    * Added socketClient.UnifiedApi.SubscribeToCallAuctionInfoUpdatesAsync subscription
    * Added MemoRegex and AddressRegex to KucoinAssetNetwork model
    * Added BizType EarnRedeem and updated EarnLock mapping values
    * Added UpdateTime to KucoinUaPosition model
    * Updated LiquidityRole on KucoinUaUserTrade to nullable

* Version 9.3.0 - 29 Jul 2026
    * Updated CryptoExchange.Net to version 12.4.0
    * Added calculation of AveragePrice on Shared order models if data is available and AveragePrice is not set
    * Added DebuggerDisplay attributes to Result models
    * Added AveragePrice property to SharedQuantity model
    * Updated SharedFuturesTicker, SharedSpotTicker, SharedTrade and SharedKline to use SharedOrderQuantity for volumes/quantities

* Version 9.2.0 - 21 Jul 2026
    * Updated CryptoExchange.Net to v12.2.0 
    * Added SpotSymbolCatalog to Shared ISpotSymbolRestClient interface
    * Added FuturesSymbolCatalog to Shared IFuturesSymbolRestClient interface
    * Added BaseAssetType, BaseAssetSubType, QuoteAssetType and QuoteAssetSubType to GetSymbolsRequest model
    * Added DisplayName to SharedSpotSymbol and SharedFuturesSymbol models
    * Added BaseAssetType, BaseAssetSubType, QuoteAssetType and QuoteAssetSubType to SharedSpotSymbol and SharedFuturesSymbol models
    * Added DebuggerDisplay attributes to Shared models
    * Updated GetTickersAsync request weight from 15 to 5

* Version 9.1.0 - 09 Jul 2026
    * Updated CryptoExchange.Net to v12.1.0
    * Added OpenPrice, LastQuantity to KucoinAllTick model
    * Added TradeId to KucoinTrade model
    * Added ContractId to KucoinFuturesTrade model
    * Added DailyInterestRate to KucoinFundingRate model
    * Added FeeTaxRate to KucoinTradeFee model
    * Added OptionSubQuantity, MaxOptionSubQuantity to KucoinUserInfo model, updated quantity properties to int type
    * Added FailureReason, FailureReasonMessage, SubStatus properties to KucoinWithdrawal model
    * Added RiskRatio, PositionMargin to KucoinUaPosition and KucoinUaPositionUpdate models
    * Added restClient.UnifiedApi.Account.SetMarginModeAsync endpoint
    * Added restClient.UnifiedApi.Account.SetIsolatedMarginAsync endpoint
    * Added closeOrder parameter to restClient.UnifiedApi.Trading.PlaceOrderAsync
    * Added restClient.UnifiedApi.ExchangeData.GetFiatPricesAsync endpoint
    * Added type parameter to restClient.UnifiedApi.ExchangeData.GetKlinesAsync endpoint
    * Added PriceChange, PriceChangePercent, IndexPrice and MarkPrice to KucoinUaTicker model
    * Added CollateralStatus to KucoinUaBalanceAsset and KucoinUaBalanceUpdate models
    * Added SubscribeToFundingFeeUpdatesAsync and SubscribeToMarkPriceUpdatesAsync subscriptions to UnifiedApi websocket client
    * Updated KucoinContract with various missing properties
    * Updated KucoinDeposit with missing properties
    * Updated DepositStatus enum values
    * Removed Incremental value for OrderBookDepth enum, added Incremental10Ms value

* Version 9.0.1 - 04 Jul 2026
    * Fixed subscribing to user streams not triggering socket authentication if a public socket was already connected

* Version 9.0.0 - 29 Jun 2026
    * Result types:
      * (Web)CallResult types are replaced by HttpResult, WebSocketResult and QueryResult with the same logic
      * WebSocketResult and QueryResult now return additional info for websocket operations
      * Updated result types to record type
      * Removed implicit result type conversion to bool, `if (result)` no longer works, instead use `if (result.Success)`
      * Fixed result object nullability hinting, for example Data might be null if Success isn't checked for true
    * Clients:
      * Added ToString overrides on base API types
      * Added Exchange property on BaseApiClient
      * Added ApiCredentials property on Api clients
      * Updated ILogger source from client name to topic specific client name
      * Removed logging from client creation
      * Fixed issue in SocketApiClient.GetSocketConnection causing requests to always wait the full max 10 seconds when there was a reconnecting socket
    * Shared APIs:
      * Added missing dedicated option types
      * Added Discover method on ISharedClient interface, returning info on supported capabilities and operations
      * Added ResetStaticExchangeParameters method on ExchangeParameters
      * Added Status property to SharedWithdrawal model
      * Added TradingModes property to SharedBalance model
      * Updated Shared ExchangeParameters parameter names to be case insensitive
      * Updated code comments
      * Replaced ExchangeResult with ExchangeCallResult type
      * Removed TradingMode from the response model, only maintained on models where it makes sense
    * Added async streaming on UserDataTracker items with StreamUpdatesAsync
    * Added cancellation token support to UserDataTracker starting
    * Added SupportedEnvironments property to PlatformInfo
    * Added Clear() method on UserClientProvider to clear all cached clients
    * Added setter to KucoinExchange.RateLimiter to allow custom rate limit settings
    * Added BizType EarnLock value 
    * Various small performance improvements
    * Fixed websocket connection attempts counting towards rate limit even when server could not be reached
    * Fixed RiskLimitLevel type on KucoinPositionRiskAdjustResultUpdate model
