// Same bridge constraint as TransportTests: the requests are captured behind the no-op bridge,
// which only the Editor configuration compiles in.
#if !UNITY_IOS && !UNITY_ANDROID

using System;
using System.Collections.Generic;
using System.Linq;
using AdaptySDK.Serialization;
using AdaptySDK.TestSupport;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// The calls that take a flow or one of its products, against RN's <c>flow</c> and
    /// <c>preload</c> samples: get_paywall_products, log_show_flow, open_web_paywall,
    /// create_web_paywall_url, preload_flows and preload_flows_for_default_audience.
    /// </summary>
    [TestFixture]
    public class FlowBridgeContractTests
    {
        private const string Module = "flow";

        private readonly BridgeRecorder _bridge = new BridgeRecorder();

        [SetUp]
        public void Setup() => _bridge.Install();

        [TearDown]
        public void TearDown() => BridgeRecorder.Uninstall();

        [Test]
        public void GetPaywallProductsSendsTheFlowBackAndDecodesTheProducts()
        {
            var request = BridgeSamples.Get(Module, "GET_PAYWALL_PRODUCTS_REQUEST");
            var reply = BridgeSamples.Get(Module, "GET_PAYWALL_PRODUCTS_RESPONSE");
            _bridge.Reply("get_paywall_products", reply.ToString());

            // The flow as the app holds it: decoded from the flow the sample sends back.
            var flow = AdaptyJson.Deserialize<AdaptyFlow>(request["flow"].ToString());
            IReadOnlyList<AdaptyPaywallProduct> products = null;
            AdaptyError error = null;
            Adapty.GetPaywallProducts(flow, (value, e) => (products, error) = (value, e));

            _bridge.AssertSentExactly("get_paywall_products", WithUnityDefaults(request));
            Assert.That(error, Is.Null);
            var expected = (JArray)reply["success"];
            Assert.That(products, Has.Count.EqualTo(expected.Count));
            for (var i = 0; i < expected.Count; i++)
            {
                Product(products[i], expected[i]);
            }
        }

        [Test]
        public void GetPaywallProductsErrorReplyIsMappedToAnAdaptyError()
        {
            var request = BridgeSamples.Get(Module, "GET_PAYWALL_PRODUCTS_REQUEST");
            var sample = BridgeSamples.Get(Module, "GET_PAYWALL_PRODUCTS_RESPONSE_ERROR");
            _bridge.Reply("get_paywall_products", sample.ToString());

            var flow = AdaptyJson.Deserialize<AdaptyFlow>(request["flow"].ToString());
            IReadOnlyList<AdaptyPaywallProduct> products = null;
            AdaptyError error = null;
            Adapty.GetPaywallProducts(flow, (value, e) => (products, error) = (value, e));

            Assert.That(products, Is.Null);
            BridgeExpect.Error(error, sample);
        }

        [Test]
        public void LogShowFlowSendsTheFlowBack()
        {
            var request = BridgeSamples.Get(Module, "LOG_SHOW_FLOW_REQUEST");
            _bridge.Reply("log_show_flow", BridgeSamples.Json(Module, "LOG_SHOW_FLOW_RESPONSE"));

            var flow = AdaptyJson.Deserialize<AdaptyFlow>(request["flow"].ToString());
            AdaptyError error = null;
            var called = false;
            Adapty.LogShowFlow(flow, e => (called, error) = (true, e));

            _bridge.AssertSentExactly("log_show_flow", WithUnityDefaults(request));
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        [Test]
        public void OpenWebPaywallSendsTheProductAndWhereToOpenIt()
        {
            var request = BridgeSamples.Get(Module, "OPEN_WEB_PAYWALL_REQUEST_WITH_PRODUCT");
            _bridge.Reply("open_web_paywall", BridgeSamples.Json(Module, "OPEN_WEB_PAYWALL_RESPONSE_SUCCESS"));

            var product = BridgeExpect.Model<AdaptyPaywallProduct>("products-full", request["product"], index: 1);
            var openIn = AdaptyJson.Deserialize<AdaptyWebPresentation>(request["open_in"].ToString(Newtonsoft.Json.Formatting.None));
            AdaptyError error = null;
            var called = false;
            Adapty.OpenWebPaywall(product, openIn, e => (called, error) = (true, e));

            _bridge.AssertSentExactly("open_web_paywall", request);
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        [Test]
        public void OpenWebPaywallOpensInTheExternalBrowserByDefault()
        {
            var request = BridgeSamples.Get(Module, "OPEN_WEB_PAYWALL_REQUEST_WITH_PRODUCT");
            _bridge.Reply("open_web_paywall", BridgeSamples.Json(Module, "OPEN_WEB_PAYWALL_RESPONSE_SUCCESS"));
            Assert.That(
                AdaptyJson.Deserialize<AdaptyWebPresentation>(request["open_in"].ToString(Newtonsoft.Json.Formatting.None)),
                Is.EqualTo(AdaptyWebPresentation.ExternalBrowser),
                "the sample should open in the external browser, the short overload's default"
            );

            var product = BridgeExpect.Model<AdaptyPaywallProduct>("products-full", request["product"], index: 1);
            Adapty.OpenWebPaywall(product, _ => { });

            _bridge.AssertSentExactly("open_web_paywall", request);
        }

        [Test]
        public void CreateWebPaywallUrlSendsTheProductAndReadsTheUrl()
        {
            var request = BridgeSamples.Get(Module, "CREATE_WEB_PAYWALL_URL_REQUEST");
            var reply = BridgeSamples.Get(Module, "CREATE_WEB_PAYWALL_URL_RESPONSE");
            _bridge.Reply("create_web_paywall_url", reply.ToString());

            var product = BridgeExpect.Model<AdaptyPaywallProduct>("products-full", request["product"], index: 1);
            string url = null;
            AdaptyError error = null;
            Adapty.CreateWebPaywallUrl(product, (value, e) => (url, error) = (value, e));

            _bridge.AssertSentExactly("create_web_paywall_url", request);
            Assert.That(error, Is.Null);
            Assert.That(url, Is.EqualTo((string)reply["success"]));
        }

        [Test]
        public void PreloadFlowsSendsThePlacementsAndTheTimeoutInSeconds()
        {
            var request = BridgeSamples.Get("preload", "PRELOAD_FLOWS_REQUEST");
            _bridge.Reply("preload_flows", BridgeSamples.Json("preload", "PRELOAD_FLOWS_RESPONSE"));

            AdaptyError error = null;
            var called = false;
            Adapty.PreloadFlows(
                request["placement_ids"].Select(id => (string)id).ToList(),
                TimeSpan.FromSeconds((double)request["load_timeout"]),
                e => (called, error) = (true, e)
            );

            _bridge.AssertSentExactly("preload_flows", request);
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        [Test]
        public void PreloadFlowsErrorReplyIsMappedToAnAdaptyError()
        {
            var request = BridgeSamples.Get("preload", "PRELOAD_FLOWS_REQUEST");
            var sample = BridgeSamples.Get("preload", "PRELOAD_FLOWS_RESPONSE_ERROR");
            _bridge.Reply("preload_flows", sample.ToString());

            AdaptyError error = null;
            Adapty.PreloadFlows(request["placement_ids"].Select(id => (string)id).ToList(), e => error = e);

            BridgeExpect.Error(error, sample);
        }

        [Test]
        public void PreloadFlowsForDefaultAudienceSendsThePlacements()
        {
            var request = BridgeSamples.Get("preload", "PRELOAD_FLOWS_FOR_DEFAULT_AUDIENCE_REQUEST");
            _bridge.Reply(
                "preload_flows_for_default_audience",
                BridgeSamples.Json("preload", "PRELOAD_FLOWS_FOR_DEFAULT_AUDIENCE_RESPONSE")
            );

            AdaptyError error = null;
            var called = false;
            Adapty.PreloadFlowsForDefaultAudience(
                request["placement_ids"].Select(id => (string)id).ToList(),
                e => (called, error) = (true, e)
            );

            _bridge.AssertSentExactly("preload_flows_for_default_audience", request);
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        /// <summary>
        /// The sample's flow with the two keys Unity always writes and RN leaves out when empty:
        /// is_tracking_purchases at its contract default and an empty remote_configs, both read
        /// natively the same as an absent key. Only added where the sample has no value of its own.
        /// </summary>
        internal static JToken WithUnityDefaults(JToken request)
        {
            var expected = request.DeepClone();
            var flow = (JObject)expected["flow"];
            if (flow["remote_configs"] == null)
            {
                flow["remote_configs"] = new JArray();
            }

            var placements = new[] { flow["placement"] }.Concat(flow["variations"].Select(v => v["placement"]));
            foreach (JObject placement in placements)
            {
                if (placement["is_tracking_purchases"] == null)
                {
                    placement["is_tracking_purchases"] = false;
                }
            }

            return expected;
        }

        private static void Product(AdaptyPaywallProduct product, JToken sample)
        {
            Assert.That(product.VendorProductId, Is.EqualTo((string)sample["vendor_product_id"]));
            Assert.That(product.AdaptyProductId, Is.EqualTo((string)sample["adapty_product_id"]));
            Assert.That(product.AccessLevelId, Is.EqualTo((string)sample["access_level_id"]));
            Assert.That(product.ProductType, Is.EqualTo((string)sample["product_type"]));
            Assert.That(product.PaywallProductIndex, Is.EqualTo((int)sample["paywall_product_index"]));
            Assert.That(product.PaywallVariationId, Is.EqualTo((string)sample["paywall_variation_id"]));
            Assert.That(product.PaywallABTestName, Is.EqualTo((string)sample["paywall_ab_test_name"]));
            Assert.That(product.PaywallName, Is.EqualTo((string)sample["paywall_name"]));
            Assert.That(product.LocalizedDescription, Is.EqualTo((string)sample["localized_description"]));
            Assert.That(product.LocalizedTitle, Is.EqualTo((string)sample["localized_title"]));
            Assert.That(product.IsFamilyShareable, Is.EqualTo((bool)sample["is_family_shareable"]));
            Assert.That(product.RegionCode, Is.EqualTo((string)sample["region_code"]));
            Assert.That(product.Price.Amount, Is.EqualTo((double)sample["price"]["amount"]));
            Assert.That(product.Price.CurrencyCode, Is.EqualTo((string)sample["price"]["currency_code"]));
            Assert.That(product.Price.CurrencySymbol, Is.EqualTo((string)sample["price"]["currency_symbol"]));
            Assert.That(product.Price.LocalizedString, Is.EqualTo((string)sample["price"]["localized_string"]));
            Assert.That(product.Subscription, sample["subscription"] == null ? Is.Null : Is.Not.Null);
        }
    }
}

#endif
