using CryptoExchange.Net;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Objects.Sockets;
using CryptoExchange.Net.SharedApis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Weex.Net.Enums;
using Weex.Net.Interfaces.Clients.FuturesApi;

namespace Weex.Net.Clients.FuturesApi
{
    internal partial class WeexSocketClientFuturesSharedApi
    {
        #region Subscribe To Incremental Order Book Updates

        public SubscribeIncrementalOrderBookOptions SubscribeIncrementalOrderBookOptions { get; } = new SubscribeIncrementalOrderBookOptions(_exchangeName, false, [15, 200], SharedOrderBookSubscriptionType.SnapshotThenIncremental)
        {
        };
        public async Task<WebSocketResult<UpdateSubscription>> SubscribeToIncrementalOrderBookUpdatesAsync(SubscribeOrderBookRequest request, Action<DataEvent<SharedIncrementalOrderBook>> handler, CancellationToken ct)
        {
            var validationError = SubscribeIncrementalOrderBookOptions.ValidateRequest(request, this);
            if (validationError != null)
                return WebSocketResult.Fail<UpdateSubscription>(_exchangeName, validationError);


            var symbol = request.Symbol!.GetSymbol(FormatSymbol);
            var result = await _api.SubscribeToOrderBookUpdatesAsync(
                symbol,
                request.Limit ?? 200,
                update =>
                {
                    handler(update.ToType(
                        new SharedIncrementalOrderBook(
                            SharedQuantityType.BaseAsset,
                            update.Data.FirstUpdateId,
                            update.Data.LastUpdateId,
                            update.Data.Asks,
                            update.Data.Bids
                            )
                    ));
                }, ct).ConfigureAwait(false);

            return result;
        }

        #endregion
    }
}
