using CryptoExchange.Net.Objects.Options;
using System;
using System.Collections.Generic;

namespace HyperLiquid.Net.Objects.Options
{
    /// <summary>
    /// Options for the HyperLiquidRestClient
    /// </summary>
    public class HyperLiquidRestOptions : RestExchangeOptions<HyperLiquidEnvironment>
    {
        /// <summary>
        /// Default options for new clients
        /// </summary>
        internal static HyperLiquidRestOptions Default { get; set; } = new HyperLiquidRestOptions()
        {
            Environment = HyperLiquidEnvironment.Live
        };

        /// <summary>
        /// ctor
        /// </summary>
        public HyperLiquidRestOptions()
        {
            Default?.Set(this);
        }

        /// <summary>
        /// The builder fee percentage to apply to orders. Defaults to null, omitting builder attribution. An explicit zero includes the builder code without charging a fee. Positive fees can be between 0.001% and 0.1%.<br />
        /// If set to a non-null value the address has to be whitelisted using <see cref="Clients.SpotApi.HyperLiquidRestClientSpotApiAccount.ApproveBuilderFeeAsync(System.Threading.CancellationToken)">restClient.SpotApi.Account.ApproveBuilderFeeAsync</see>
        /// </summary>
        public decimal? BuilderFeePercentage { get; set; }

        /// <summary>
        /// Address of the builder
        /// </summary>
        public string BuilderAddress { get; set; } = "0x64134a9577A857BcC5dAfa42E1647E1439e5F8E7".ToLower();

        /// <summary>
        /// If set requests will only be accepted by the server if they're received within (RequestTime + ExpiresAfter) timespan
        /// </summary>
        public TimeSpan? ExpiresAfter { get; set; }

        /// <summary>
        /// Optional client-scoped digest signer. Takes a hex digest and the current private key and
        /// returns the r, s and v signature fields. Overrides the global signer for this client only.
        /// </summary>
        public Func<string, string, Dictionary<string, object>>? SignRequestDelegate { get; set; }

        /// <summary>
        /// Optional client-scoped millisecond nonce generator for exchange actions. When set, overrides the default
        /// monotonic wall-clock nonce for this client so multiple processes sharing one signer key can use disjoint
        /// nonce lanes without colliding.
        /// </summary>
        public Func<long>? NonceGenerator { get; set; }

        /// <summary>
        /// Spot API options
        /// </summary>
        public RestApiOptions SpotOptions { get; private set; } = new RestApiOptions();
        /// <summary>
        /// Futures API options
        /// </summary>
        public RestApiOptions FuturesOptions { get; private set; } = new RestApiOptions();

        internal HyperLiquidRestOptions Set(HyperLiquidRestOptions targetOptions)
        {
            targetOptions = base.Set<HyperLiquidRestOptions>(targetOptions);
            targetOptions.BuilderFeePercentage = BuilderFeePercentage;
            targetOptions.BuilderAddress = BuilderAddress;
            targetOptions.ExpiresAfter = ExpiresAfter;
            targetOptions.SignRequestDelegate = SignRequestDelegate;
            targetOptions.NonceGenerator = NonceGenerator;
            targetOptions.SpotOptions = SpotOptions.Set(targetOptions.SpotOptions);
            targetOptions.FuturesOptions = FuturesOptions.Set(targetOptions.FuturesOptions);
            return targetOptions;
        }
    }
}
