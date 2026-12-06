// Same bridge constraint as BridgeContractTests: the requests are captured behind the no-op
// bridge, which only the Editor configuration compiles in.
#if !UNITY_IOS && !UNITY_ANDROID

using System;
using System.Collections.Generic;
using AdaptySDK.Serialization;
using AdaptySDK.TestSupport;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// The React Native SDK 4.6 samples for flow localization, played through the no-op bridge:
    /// the create request with the localization defaults, and a custom resolver's ask and answer.
    /// <see cref="FlowLocalizationTests"/> covers the behaviour; these pin the wire shapes against
    /// what another wrapper sends.
    /// </summary>
    [TestFixture]
    public class FlowLocalizationBridgeContractTests
    {
        private const string UiModule = "ui-methods";
        private const string EventsModule = "events";

        private readonly BridgeRecorder _bridge = new BridgeRecorder();

        [SetUp]
        public void Setup() => _bridge.Install();

        [TearDown]
        public void TearDown()
        {
            BridgeRecorder.Uninstall();
            AdaptyUILocalizationResolvers.ResetLocalizationResolvers();
        }

        [Test]
        public void CreateFlowViewSendsTheLocalizationDefaultsAndDecodesTheView()
        {
            var requestSample = BridgeSamples.Get(UiModule, "ADAPTY_UI_CREATE_FLOW_VIEW_REQUEST");
            var flow = AdaptyJson.Deserialize<AdaptyFlow>(requestSample["flow"].ToString());
            var reply = BridgeSamples.Get(UiModule, "ADAPTY_UI_CREATE_FLOW_VIEW_RESPONSE");
            _bridge.Reply("adapty_ui_create_flow_view", reply.ToString());

            AdaptyUIFlowView view = null;
            AdaptyError error = null;
            AdaptyUI.CreateFlowView(
                flow,
                new AdaptyUICreateFlowViewParameters()
                    .SetLoadTimeout(TimeSpan.FromSeconds(5))
                    .SetPreloadProducts(true)
                    .SetEnableSafeAreaPaddings(true),
                (value, e) => (view, error) = (value, e)
            );

            // Exact but for the flow Unity hands back: it writes the contract's defaults
            // (is_tracking_purchases false, remote_configs []) where RN's sample leaves them out.
            _bridge.AssertSent("adapty_ui_create_flow_view", requestSample);
            Assert.That(
                BridgeSamples.Differences(requestSample, _bridge.LastRequest().ToString(), exact: true),
                Is.EquivalentTo(
                    new[]
                    {
                        "$.flow.placement.is_tracking_purchases: not in the sample, got false",
                        "$.flow.remote_configs: not in the sample, got []",
                        "$.flow.variations[0].placement.is_tracking_purchases: not in the sample, got false",
                    }
                )
            );
            Assert.That(error, Is.Null);
            Assert.That(view, Is.Not.Null);
            Assert.That(view.Id, Is.EqualTo((string)reply["success"]["id"]));
            Assert.That(view.PlacementId, Is.EqualTo((string)reply["success"]["placement_id"]));
            Assert.That(view.VariationId, Is.EqualTo((string)reply["success"]["variation_id"]));
        }

        [Test]
        public void AnAskIsAnsweredWithTheSampleAnswer()
        {
            var ask = (JObject)BridgeSamples.Get(EventsModule, "EVENT_FLOW_VIEW_DID_ASK_LOCALIZATION").DeepClone();
            var answer = BridgeSamples.Get(UiModule, "FLOW_VIEW_DID_ANSWER_LOCALIZATION_REQUEST");
            _bridge.Reply(
                "flow_view_did_answer_localization",
                BridgeSamples.Json(UiModule, "FLOW_VIEW_DID_ANSWER_LOCALIZATION_RESPONSE_SUCCESS")
            );

            IReadOnlyList<string> seenPreferred = null;
            AdaptyUILocalizationSource seenSource = null;
            // The sample's resolver_id is RN's; Unity's ids are minted per call, so the ask is
            // pointed at one registered here, as CreateFlowView would have.
            ask["resolver_id"] = AdaptyUILocalizationResolvers.Register(
                (preferred, source) =>
                {
                    seenPreferred = preferred;
                    seenSource = source;
                    return (string)answer["result"];
                }
            );

            Adapty.OnMessage((string)ask["id"], ask.ToString());

            _bridge.AssertSentExactly("flow_view_did_answer_localization", answer);
            Assert.That(seenPreferred, Is.EqualTo(ask["preferred_locales"].ToObject<string[]>()));
            Assert.That(seenSource.Locales, Is.EqualTo(ask["locales"].ToObject<string[]>()));
            Assert.That(seenSource.DefaultLocale, Is.EqualTo((string)ask["default_locale"]));
        }
    }
}

#endif
