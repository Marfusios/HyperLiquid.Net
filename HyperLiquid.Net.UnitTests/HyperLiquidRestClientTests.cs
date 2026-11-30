using CryptoExchange.Net.Authentication;
using CryptoExchange.Net.Clients;
using NUnit.Framework;
using System.Collections.Generic;
using System.Net.Http;
using HyperLiquid.Net.Clients;
using CryptoExchange.Net.Objects;
using CryptoExchange.Net.Converters.SystemTextJson;
using Nethereum.Signer;
using System.Net.Sockets;
using Nethereum.Hex.HexConvertors.Extensions;
using Nethereum.Signer.Crypto;
using System.Reflection;

namespace HyperLiquid.Net.UnitTests
{
    [TestFixture()]
    public class HyperLiquidRestClientTests
    {
        [Test]
        public void CheckNonDeterministSignatureExample1()
        {
            string hash = null;
            const string secret = "0xbb";
            // The production nonce is monotonic wall-clock time, not the helper's mocked time.
            // Verify the actual signed digest independently; the fixed action vector is tested below.
            var authProvider = new HyperLiquidAuthenticationProvider(new ApiCredentials("0xaa", secret), (digest, key) =>
            {
                hash = digest;
                return HyperLiquidAuthenticationProvider.SignRequest(digest, key);
            });
            var client = (RestApiClient)new HyperLiquidRestClient().SpotApi;

            CryptoExchange.Net.Testing.TestHelpers.CheckSignature(
                client,
                authProvider,
                HttpMethod.Post,
                "/exchange",
                (uriParams, bodyParams, headers) =>
                {
                    var signature = (Dictionary<string, object>)bodyParams["signature"];
                    var privateKey = new ECKey(secret.HexToByteArray(), true);
                    var r = signature["r"].ToString();
                    var s = signature["s"].ToString();
                    if (!r.StartsWith("0x"))
                    {
                        return $"bad start for r :{r}";
                    }
                    if (!s.StartsWith("0x"))
                    {
                        return $"bad start for s :{s}";
                    }
                    if (!int.TryParse(signature["v"].ToString(), out var v))
                    {
                        return $"v is not an int : {signature["v"]}";
                    }
                    ECDSASignature eCDSASignature = new ECDSASignature(
                            new Org.BouncyCastle.Math.BigInteger(r.Substring(2), 16),
                            new Org.BouncyCastle.Math.BigInteger(s.Substring(2), 16)
                            );
                    var binaryHash = hash.HexToByteArray();
                    var verifyResult = privateKey.Verify(binaryHash, eCDSASignature);
                    if (!verifyResult)
                    {
                        return "Bad Signature";
                    }
                    var recId = ECKey.RecoverFromSignature(eCDSASignature, binaryHash, true, privateKey.GetPubKey(false));
                    if (recId + 27 != v)
                    {
                        return $"Bad v. Expecting {recId + 27}, got {v}";
                    }
                    return "Good";
                },
                "Good",
                new Dictionary<string, object>
                {
                    { "action", new ParameterCollection
                        {
                            { "type", "order" },
                            { "orders", new [] {
                                new Dictionary<string, object>{
                                    { "symbol", 105 },
                                    { "a", "123" }
                                }

                            } }
                        }
                    },
                },
                DateTimeConverter.ParseFromDouble(1499827320559),
                true,
                false);
        }

        [Test]
        public void CheckFixedNonceActionDigestExample1()
        {
            var provider = new HyperLiquidAuthenticationProvider(new ApiCredentials("0xaa", "0xbb"));
            var action = new ParameterCollection
            {
                { "type", "order" },
                { "orders", new[] { new Dictionary<string, object> { { "symbol", 105 }, { "a", "123" } } } }
            };
            var connectionId = (byte[])typeof(HyperLiquidAuthenticationProvider)
                .GetMethod("GenerateActionHash", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(provider, new object[] { action, 1499827320559L, null, null })!;
            // Independent vector: hyperliquid-python-sdk action_hash + eth_account encode_typed_data.
            Assert.That(connectionId.ToHex(), Is.EqualTo("f9985273d4672a11672a6477f7a18accef411fba3906c9443e5d661ca9b3674a"));
            var domain = new Dictionary<string, object>
            {
                { "chainId", 1337 }, { "name", "Exchange" },
                { "verifyingContract", "0x0000000000000000000000000000000000000000" }, { "version", "1" }
            };
            var types = new Dictionary<string, object>
            {
                { "Agent", new List<object>
                    {
                        new Dictionary<string, object> { { "name", "source" }, { "type", "string" } },
                        new Dictionary<string, object> { { "name", "connectionId" }, { "type", "bytes32" } }
                    }
                }
            };
            var agent = new Dictionary<string, object> { { "source", "a" }, { "connectionId", connectionId } };
            var digest = new Nethereum.Util.Sha3Keccack().CalculateHash(provider.EncodeEip721(domain, types, agent));
            Assert.That(digest.ToHex(), Is.EqualTo("54576825fac50045c4410694701d622aefd16210c30fa53d2b8e7e7dbf61eba3"));
        }

        [Test]
        public void CheckCustomNonceGeneratorOverridesDefaultNonce()
        {
            const long expectedNonce = 1796048492321L;
            string capturedHash = null;
            const string secret = "0xbb";
            var provider = new HyperLiquidAuthenticationProvider(
                new ApiCredentials("0xaa", secret),
                (digest, key) =>
                {
                    capturedHash = digest;
                    return HyperLiquidAuthenticationProvider.SignRequest(digest, key);
                },
                () => expectedNonce);
            var client = (RestApiClient)new HyperLiquidRestClient().SpotApi;

            CryptoExchange.Net.Testing.TestHelpers.CheckSignature(
                client,
                provider,
                HttpMethod.Post,
                "/exchange",
                (uriParams, bodyParams, headers) =>
                {
                    if (!bodyParams.TryGetValue("nonce", out var raw) || (long)raw != expectedNonce)
                        return $"Bad nonce: {raw}";
                    return string.IsNullOrEmpty(capturedHash) ? "Missing digest" : "Good";
                },
                "Good",
                new Dictionary<string, object>
                {
                    { "action", new ParameterCollection
                        {
                            { "type", "order" },
                            { "orders", new[] { new Dictionary<string, object> { { "symbol", 105 }, { "a", "123" } } } }
                        }
                    },
                },
                DateTimeConverter.ParseFromDouble(1499827320559),
                true,
                false);
        }

        [Test]
        public void CheckInterfaces()
        {
            CryptoExchange.Net.Testing.TestHelpers.CheckForMissingRestInterfaces<HyperLiquidRestClient>(["IHyperLiquidRestClientAccount", "IHyperLiquidRestClientExchangeData", "IHyperLiquidRestClientTrading"]);
            CryptoExchange.Net.Testing.TestHelpers.CheckForMissingSocketInterfaces<HyperLiquidSocketClient>(["IHyperLiquidSocketClientApi"]);
        }
    }
}
