// Same bridge constraint as TransportTests: the requests are captured behind the no-op bridge,
// which only the Editor configuration compiles in.
#if !UNITY_IOS && !UNITY_ANDROID

using System;
using System.Collections.Generic;
using AdaptySDK.Noop;
using AdaptySDK.TestSupport;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// The React Native SDK's bridge contract tests, ported: a public method against the RN sample
    /// of its request and of its reply, exchanged through <see cref="AdaptyNoop.Handler"/> the way
    /// RN exchanges them through its mocked native module.
    /// </summary>
    /// <remarks>
    /// <see cref="TransportTests"/> pins what Unity sends byte for byte in its own snapshots. These
    /// pin something those cannot: that the request carries what another wrapper sends for the
    /// same call, and that a reply written by someone else decodes into every public member it
    /// fills. Decoded values are compared with the sample rather than with literals, so a refresh
    /// of the fixtures needs no edit here. The legacy onboarding calls are in
    /// <see cref="LegacyOnboardingBridgeContractTests"/>.
    ///
    /// Requests that are nothing but the sample are matched exactly; the partial match is kept for
    /// the one request where Unity adds a key of its own. So far this plays get_flow,
    /// get_flow_for_default_audience, get_current_installation_status and is_activated, and the
    /// legacy onboarding calls: 21 of the 109 imported samples. Every RN module is imported under
    /// <c>Fixtures/bridge/</c>, but the rest of flow (log_show_flow, get_paywall_products, web
    /// paywalls), every flow view method in ui-methods, most of activation, and profile, purchase,
    /// configuration, events and the remaining modules are not played by any test yet.
    /// </remarks>
    [TestFixture]
    public class BridgeContractTests
    {
        private readonly BridgeRecorder _bridge = new BridgeRecorder();

        [SetUp]
        public void Setup() => _bridge.Install();

        [TearDown]
        public void TearDown() => BridgeRecorder.Uninstall();

        [Test]
        public void GetFlowSendsTheRequestAndDecodesTheFlow()
        {
            var reply = BridgeSamples.Get("flow", "GET_FLOW_RESPONSE");
            _bridge.Reply("get_flow", reply.ToString());

            AdaptyFlow flow = null;
            AdaptyError error = null;
            Adapty.GetFlow("test_placement", (value, e) => (flow, error) = (value, e));

            // The short overload sends no fetch policy and no timeout, as RN's sample does not.
            _bridge.AssertSentExactly("get_flow", BridgeSamples.Get("flow", "GET_FLOW_REQUEST"));
            Assert.That(error, Is.Null);
            AssertFlowMatchesSample(flow, reply["success"]);
            Assert.That((string)reply["success"]["variation_name"], Is.Not.Null, "the sample should carry the optional variation_name");
        }

        [Test]
        public void GetFlowErrorReplyIsMappedToAnAdaptyError()
        {
            var sample = BridgeSamples.Get("flow", "GET_FLOW_RESPONSE_ERROR");
            _bridge.Reply("get_flow", sample.ToString());

            AdaptyFlow flow = null;
            AdaptyError error = null;
            Adapty.GetFlow("test_placement", (value, e) => (flow, error) = (value, e));

            Assert.That(flow, Is.Null);
            AssertMatchesSampleError(error, sample);
        }

        [Test]
        public void GetFlowForDefaultAudienceSendsTheRequestAndDecodesTheFlow()
        {
            var reply = BridgeSamples.Get("flow", "GET_FLOW_FOR_DEFAULT_AUDIENCE_RESPONSE");
            _bridge.Reply("get_flow_for_default_audience", reply.ToString());

            AdaptyFlow flow = null;
            AdaptyError error = null;
            Adapty.GetFlowForDefaultAudience("test_placement_default", (value, e) => (flow, error) = (value, e));

            _bridge.AssertSentExactly(
                "get_flow_for_default_audience",
                BridgeSamples.Get("flow", "GET_FLOW_FOR_DEFAULT_AUDIENCE_REQUEST")
            );
            Assert.That(error, Is.Null);
            // This reply has no variation_name: together with the get_flow case, the optional key is
            // pinned both ways, present and absent.
            Assert.That(reply["success"]["variation_name"], Is.Null, "the sample should leave out variation_name");
            AssertFlowMatchesSample(flow, reply["success"]);
        }

        [Test]
        public void GetFlowForDefaultAudienceSendsTheFetchPolicyWithItsMaxAge()
        {
            _bridge.Reply("get_flow_for_default_audience", BridgeSamples.Json("flow", "GET_FLOW_FOR_DEFAULT_AUDIENCE_RESPONSE"));

            Adapty.GetFlowForDefaultAudience(
                "test_placement_default",
                AdaptyPlacementFetchPolicy.ReturnCacheDataIfNotExpiredElseLoad(TimeSpan.FromMinutes(5)),
                (_, __) => { }
            );

            var sample = BridgeSamples.Get("flow", "GET_FLOW_FOR_DEFAULT_AUDIENCE_REQUEST");
            sample["fetch_policy"] = Newtonsoft.Json.Linq.JObject.Parse(
                "{\"type\":\"return_cache_data_if_not_expired_else_load\",\"max_age\":300}"
            );
            _bridge.AssertSentExactly("get_flow_for_default_audience", sample);
        }

        [Test]
        public void GetCurrentInstallationStatusSendsTheBareRequest()
        {
            _bridge.Reply(
                "get_current_installation_status",
                BridgeSamples.Json("installation", "GET_CURRENT_INSTALLATION_STATUS_RESPONSE_NOT_DETERMINED")
            );

            Adapty.GetCurrentInstallationStatus((_, __) => { });

            _bridge.AssertSentExactly(
                "get_current_installation_status",
                BridgeSamples.Get("installation", "GET_CURRENT_INSTALLATION_STATUS_REQUEST")
            );
        }

        [Test]
        public void DeterminedInstallationStatusCarriesItsDetails()
        {
            var reply = BridgeSamples.Get("installation", "GET_CURRENT_INSTALLATION_STATUS_RESPONSE_DETERMINED");
            _bridge.Reply("get_current_installation_status", reply.ToString());

            AdaptyInstallationStatus status = null;
            AdaptyError error = null;
            Adapty.GetCurrentInstallationStatus((value, e) => (status, error) = (value, e));

            var details = reply["success"]["details"];
            Assert.That(error, Is.Null);
            Assert.That(status.Status, Is.EqualTo(AdaptyInstallationStatusType.Determined));
            Assert.That(status.Details, Is.Not.Null);
            Assert.That(status.Details.InstallId, Is.EqualTo((string)details["install_id"]));
            Assert.That(status.Details.AppLaunchCount, Is.EqualTo((long)details["app_launch_count"]));
            Assert.That(status.Details.Payload, Is.EqualTo((string)details["payload"]));
            Assert.That(
                status.Details.InstallTime.ToUniversalTime(),
                Is.EqualTo(
                    DateTime.Parse(
                        (string)details["install_time"],
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal
                    )
                )
            );
        }

        [TestCase("GET_CURRENT_INSTALLATION_STATUS_RESPONSE_NOT_DETERMINED", AdaptyInstallationStatusType.NotDetermined)]
        [TestCase("GET_CURRENT_INSTALLATION_STATUS_RESPONSE_NOT_AVAILABLE", AdaptyInstallationStatusType.NotAvailable)]
        public void UndeterminedInstallationStatusHasNoDetails(string sample, AdaptyInstallationStatusType expected)
        {
            _bridge.Reply("get_current_installation_status", BridgeSamples.Json("installation", sample));

            AdaptyInstallationStatus status = null;
            AdaptyError error = null;
            Adapty.GetCurrentInstallationStatus((value, e) => (status, error) = (value, e));

            Assert.That(error, Is.Null);
            Assert.That(status.Status, Is.EqualTo(expected));
            Assert.That(status.Details, Is.Null);
        }

        [TestCase("IS_ACTIVATED_RESPONSE_TRUE", true)]
        [TestCase("IS_ACTIVATED_RESPONSE_FALSE", false)]
        public void IsActivatedSendsTheBareRequestAndReadsTheFlag(string sample, bool expected)
        {
            _bridge.Reply("is_activated", BridgeSamples.Json("activation", sample));

            bool? activated = null;
            AdaptyError error = null;
            Adapty.IsActivated((value, e) => (activated, error) = (value, e));

            _bridge.AssertSentExactly("is_activated", BridgeSamples.Get("activation", "IS_ACTIVATED_REQUEST"));
            Assert.That(error, Is.Null);
            Assert.That(activated, Is.EqualTo(expected));
        }

        /// <summary>
        /// Every public member a flow reply fills, against the reply itself: optional ones too,
        /// since the strict decoder rejects a missing required key but turns a renamed optional
        /// one into a silent null.
        /// </summary>
        internal static void AssertFlowMatchesSample(AdaptyFlow flow, Newtonsoft.Json.Linq.JToken sample)
        {
            Assert.That(flow, Is.Not.Null);
            AssertPlacementMatchesSample(flow.Placement, sample["placement"]);
            Assert.That(flow.InstanceIdentity, Is.EqualTo((string)sample["flow_id"]));
            Assert.That(flow.Name, Is.EqualTo((string)sample["flow_name"]));
            Assert.That(flow.VariationId, Is.EqualTo((string)sample["variation_id"]));
            Assert.That(flow.VariationName, Is.EqualTo((string)sample["variation_name"]));

            var variations = (Newtonsoft.Json.Linq.JArray)sample["variations"];
            Assert.That(flow.Paywalls, Has.Count.EqualTo(variations.Count));
            for (var i = 0; i < variations.Count; i++)
            {
                var paywall = flow.Paywalls[i];
                var expected = variations[i];
                AssertPlacementMatchesSample(paywall.Placement, expected["placement"]);
                Assert.That(paywall.InstanceIdentity, Is.EqualTo((string)expected["paywall_id"]));
                Assert.That(paywall.Name, Is.EqualTo((string)expected["paywall_name"]));
                Assert.That(paywall.VariationId, Is.EqualTo((string)expected["variation_id"]));

                var products = (Newtonsoft.Json.Linq.JArray)expected["products"];
                Assert.That(paywall.ProductIdentifiers, Has.Count.EqualTo(products.Count));
                for (var j = 0; j < products.Count; j++)
                {
                    var product = paywall.ProductIdentifiers[j];
                    Assert.That(product.VendorProductId, Is.EqualTo((string)products[j]["vendor_product_id"]));
                    Assert.That(product._AdaptyProductId, Is.EqualTo((string)products[j]["adapty_product_id"]));
                    Assert.That(product.BasePlanId, Is.EqualTo((string)products[j]["base_plan_id"]));
                }
            }
        }

        internal static void AssertPlacementMatchesSample(AdaptyPlacement placement, Newtonsoft.Json.Linq.JToken sample)
        {
            Assert.That(placement, Is.Not.Null);
            Assert.That(placement.Id, Is.EqualTo((string)sample["developer_id"]));
            Assert.That(placement.AudienceName, Is.EqualTo((string)sample["audience_name"]));
            Assert.That(placement.Revision, Is.EqualTo((long)sample["revision"]));
            Assert.That(placement.ABTestName, Is.EqualTo((string)sample["ab_test_name"]));
            Assert.That(placement.PlacementAudienceVersionId, Is.EqualTo((string)sample["placement_audience_version_id"]));
        }

        internal static void AssertMatchesSampleError(AdaptyError error, Newtonsoft.Json.Linq.JToken sample)
        {
            Assert.That(error, Is.Not.Null, "the error reply was not reported");
            Assert.That((int)error.Code, Is.EqualTo((int)sample["error"]["adapty_code"]));
            Assert.That(error.Message, Is.EqualTo((string)sample["error"]["message"]));
            Assert.That(error.Detail, Is.EqualTo((string)sample["error"]["detail"]));
        }
    }

    /// <summary>
    /// The no-op bridge set up the way RN's <c>createNativeModuleMock</c> is: a reply registered
    /// per method, every request recorded. A method with no reply gets an error back rather than a
    /// silent success, so a test that forgot one fails on what it asserts.
    /// </summary>
    internal sealed class BridgeRecorder
    {
        private readonly Dictionary<string, string> _replies = new Dictionary<string, string>();
        private readonly List<(string Method, string Request)> _calls = new List<(string, string)>();

        public void Install()
        {
            _replies.Clear();
            _calls.Clear();
            AdaptyNoop.Handler = (method, request) =>
            {
                _calls.Add((method, request));
                return _replies.TryGetValue(method, out var reply)
                    ? reply
                    : "{\"error\":{\"adapty_code\":0,\"message\":\"no reply registered for " + method + "\"}}";
            };
        }

        public static void Uninstall() => AdaptyNoop.Handler = null;

        public void Reply(string method, string reply) => _replies[method] = reply;

        public Newtonsoft.Json.Linq.JObject LastRequest()
        {
            Assert.That(_calls, Is.Not.Empty, "nothing reached the bridge");
            return Newtonsoft.Json.Linq.JObject.Parse(_calls[_calls.Count - 1].Request);
        }

        /// <summary>
        /// The last call went to <paramref name="method"/> and its request contains the sample.
        /// </summary>
        public void AssertSent(string method, Newtonsoft.Json.Linq.JToken sample)
        {
            Assert.That(_calls, Is.Not.Empty, "nothing reached the bridge");
            var (sentMethod, request) = _calls[_calls.Count - 1];
            Assert.That(sentMethod, Is.EqualTo(method));
            Assert.That((string)sample["method"], Is.EqualTo(method), "the sample is for another method");
            BridgeSamples.AssertRequestContains(sample, request);
        }

        /// <summary>
        /// The last call went to <paramref name="method"/> and its request is the sample, with no
        /// key the sample lacks.
        /// </summary>
        public void AssertSentExactly(string method, Newtonsoft.Json.Linq.JToken sample)
        {
            Assert.That(_calls, Is.Not.Empty, "nothing reached the bridge");
            var (sentMethod, request) = _calls[_calls.Count - 1];
            Assert.That(sentMethod, Is.EqualTo(method));
            Assert.That((string)sample["method"], Is.EqualTo(method), "the sample is for another method");
            BridgeSamples.AssertRequestEquals(sample, request);
        }
    }
}

#endif
