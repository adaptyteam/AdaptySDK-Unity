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
    /// same call, and that a reply written by someone else decodes. The legacy onboarding calls
    /// are in <see cref="LegacyOnboardingBridgeContractTests"/>.
    ///
    /// So far this covers the flow, installation status and activation-state calls and the legacy
    /// onboarding ones: the methods that had no transport test of their own. Every RN module is
    /// imported under <c>Fixtures/bridge/</c>, but profile, purchase, configuration, events and the
    /// rest are not yet played by any test here.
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
            _bridge.Reply("get_flow", BridgeSamples.Json("flow", "GET_FLOW_RESPONSE"));

            AdaptyFlow flow = null;
            AdaptyError error = null;
            Adapty.GetFlow("test_placement", (value, e) => (flow, error) = (value, e));

            // The short overload sends no fetch policy and no timeout, as RN's sample does not.
            _bridge.AssertSentExactly("get_flow", BridgeSamples.Get("flow", "GET_FLOW_REQUEST"));
            Assert.That(error, Is.Null);
            Assert.That(flow, Is.Not.Null);
            Assert.That(flow.InstanceIdentity, Is.EqualTo("flow_test_placement"));
            Assert.That(flow.VariationId, Is.EqualTo("variation_123"));
            Assert.That(flow.Placement.Id, Is.EqualTo("test_placement"));
            Assert.That(flow.Placement.AudienceName, Is.EqualTo("all_users"));
            Assert.That(flow.Paywalls, Has.Count.EqualTo(1));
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
            _bridge.Reply("get_flow_for_default_audience", BridgeSamples.Json("flow", "GET_FLOW_FOR_DEFAULT_AUDIENCE_RESPONSE"));

            AdaptyFlow flow = null;
            AdaptyError error = null;
            Adapty.GetFlowForDefaultAudience("test_placement_default", (value, e) => (flow, error) = (value, e));

            _bridge.AssertSent("get_flow_for_default_audience", BridgeSamples.Get("flow", "GET_FLOW_FOR_DEFAULT_AUDIENCE_REQUEST"));
            Assert.That(error, Is.Null);
            Assert.That(flow, Is.Not.Null);
            Assert.That(flow.InstanceIdentity, Is.EqualTo("flow_default_audience"));
            Assert.That(flow.VariationId, Is.EqualTo("default_variation_123"));
            Assert.That(flow.Placement.Id, Is.EqualTo("test_placement_default"));
            Assert.That(flow.Placement.AudienceName, Is.EqualTo("default_audience"));
            Assert.That(flow.Paywalls, Has.Count.EqualTo(1));
        }

        [Test]
        public void GetFlowForDefaultAudienceSendsTheFetchPolicy()
        {
            _bridge.Reply("get_flow_for_default_audience", BridgeSamples.Json("flow", "GET_FLOW_FOR_DEFAULT_AUDIENCE_RESPONSE"));

            Adapty.GetFlowForDefaultAudience(
                "test_placement_default",
                AdaptyPlacementFetchPolicy.ReturnCacheDataElseLoad,
                (_, __) => { }
            );

            var request = _bridge.LastRequest();
            Assert.That((string)request["fetch_policy"]["type"], Is.EqualTo("return_cache_data_else_load"));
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
            _bridge.Reply(
                "get_current_installation_status",
                BridgeSamples.Json("installation", "GET_CURRENT_INSTALLATION_STATUS_RESPONSE_DETERMINED")
            );

            AdaptyInstallationStatus status = null;
            AdaptyError error = null;
            Adapty.GetCurrentInstallationStatus((value, e) => (status, error) = (value, e));

            Assert.That(error, Is.Null);
            Assert.That(status.Status, Is.EqualTo(AdaptyInstallationStatusType.Determined));
            Assert.That(status.Details, Is.Not.Null);
            Assert.That(status.Details.InstallId, Is.EqualTo("install_abc123"));
            Assert.That(status.Details.AppLaunchCount, Is.EqualTo(42));
            Assert.That(status.Details.Payload, Is.EqualTo("test_payload_data"));
            Assert.That(
                status.Details.InstallTime.ToUniversalTime(),
                Is.EqualTo(new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc))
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
            BridgeSamples.AssertRequestEquals(sample, request);
        }
    }
}

#endif
