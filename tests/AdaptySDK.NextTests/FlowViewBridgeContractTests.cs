// Same bridge constraint as TransportTests: the requests are captured behind the no-op bridge,
// which only the Editor configuration compiles in.
#if !UNITY_IOS && !UNITY_ANDROID

using System;
using System.Collections.Generic;
using AdaptySDK.TestSupport;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// The flow view calls against RN's <c>ui-methods</c> samples: create, present, dismiss,
    /// destroy, show_dialog and send_app_message. Every call after create is made on the view the
    /// create reply decoded, as an app would. Also the localization ask from the <c>events</c>
    /// samples and the answer it gets, flow_view_did_answer_localization;
    /// <see cref="FlowLocalizationTests"/> covers the behaviour around them.
    /// </summary>
    [TestFixture]
    public class FlowViewBridgeContractTests
    {
        private const string Module = "ui-methods";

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
        public void CreateFlowViewSendsTheFlowAndItsParametersAndDecodesTheView()
        {
            var request = BridgeSamples.Get(Module, "ADAPTY_UI_CREATE_FLOW_VIEW_REQUEST");
            var reply = BridgeSamples.Get(Module, "ADAPTY_UI_CREATE_FLOW_VIEW_RESPONSE");
            _bridge.Reply("adapty_ui_create_flow_view", reply.ToString());

            var flow = BridgeExpect.Decode<AdaptyFlow>(request["flow"]);
            var parameters = new AdaptyUICreateFlowViewParameters()
                .SetPreloadProducts((bool)request["preload_products"])
                .SetLoadTimeout(TimeSpan.FromSeconds((double)request["load_timeout"]))
                .SetEnableSafeAreaPaddings((bool)request["enable_safe_area_paddings"]);
            AdaptyUIFlowView view = null;
            AdaptyError error = null;
            AdaptyUI.CreateFlowView(
                flow,
                request["preferred_locales"].ToObject<string[]>(),
                parameters,
                (value, e) => (view, error) = (value, e)
            );

            _bridge.AssertSentExactly("adapty_ui_create_flow_view", BridgeExpect.WithUnityFlowDefaults(request));
            Assert.That(error, Is.Null);
            Assert.That(view.Id, Is.EqualTo((string)reply["success"]["id"]));
            Assert.That(view.PlacementId, Is.EqualTo((string)reply["success"]["placement_id"]));
            Assert.That(view.VariationId, Is.EqualTo((string)reply["success"]["variation_id"]));
        }

        [Test]
        public void CreateFlowViewSendsTheStartPayload()
        {
            var request = BridgeSamples.Get(Module, "ADAPTY_UI_CREATE_FLOW_VIEW_REQUEST_WITH_START_PAYLOAD");
            var reply = BridgeSamples.Get(Module, "ADAPTY_UI_CREATE_FLOW_VIEW_RESPONSE");
            _bridge.Reply("adapty_ui_create_flow_view", reply.ToString());

            var parameters = new AdaptyUICreateFlowViewParameters()
                .SetPreloadProducts((bool)request["preload_products"])
                .SetLoadTimeout(TimeSpan.FromSeconds((double)request["load_timeout"]))
                .SetEnableSafeAreaPaddings((bool)request["enable_safe_area_paddings"])
                .SetStartPayload(StartPayload(request));
            AdaptyUIFlowView view = null;
            AdaptyError error = null;
            AdaptyUI.CreateFlowView(
                BridgeExpect.Decode<AdaptyFlow>(request["flow"]),
                request["preferred_locales"].ToObject<string[]>(),
                parameters,
                (value, e) => (view, error) = (value, e)
            );

            _bridge.AssertSentExactly("adapty_ui_create_flow_view", BridgeExpect.WithUnityFlowDefaults(request));
            Assert.That(error, Is.Null);
            Assert.That(view.Id, Is.EqualTo((string)reply["success"]["id"]));
        }

        [TestCase("ADAPTY_UI_PRESENT_FLOW_VIEW_REQUEST_FULL_SCREEN", AdaptyUIIOSPresentationStyle.FullScreen)]
        [TestCase("ADAPTY_UI_PRESENT_FLOW_VIEW_REQUEST_PAGE_SHEET", AdaptyUIIOSPresentationStyle.PageSheet)]
        public void PresentFlowViewSendsTheViewAndThePresentationStyle(string sample, AdaptyUIIOSPresentationStyle style)
        {
            var view = CreatedView();
            _bridge.Reply("adapty_ui_present_flow_view", BridgeSamples.Json(Module, "ADAPTY_UI_PRESENT_FLOW_VIEW_RESPONSE"));

            BridgeExpect.Succeeds(done => AdaptyUI.PresentFlowView(view, style, done));

            _bridge.AssertSentExactly("adapty_ui_present_flow_view", BridgeSamples.Get(Module, sample));
        }

        [Test]
        public void PresentFlowViewIsFullScreenByDefault()
        {
            var view = CreatedView();
            _bridge.Reply("adapty_ui_present_flow_view", BridgeSamples.Json(Module, "ADAPTY_UI_PRESENT_FLOW_VIEW_RESPONSE"));

            BridgeExpect.Succeeds(done => view.Present(done));

            _bridge.AssertSentExactly(
                "adapty_ui_present_flow_view",
                BridgeSamples.Get(Module, "ADAPTY_UI_PRESENT_FLOW_VIEW_REQUEST_FULL_SCREEN")
            );
        }

        [Test]
        public void DismissFlowViewSendsTheViewAndWhetherToDestroyIt()
        {
            var view = CreatedView();
            var request = BridgeSamples.Get(Module, "ADAPTY_UI_DISMISS_FLOW_VIEW_REQUEST");
            _bridge.Reply("adapty_ui_dismiss_flow_view", BridgeSamples.Json(Module, "ADAPTY_UI_DISMISS_FLOW_VIEW_RESPONSE"));

            BridgeExpect.Succeeds(done => AdaptyUI.DismissFlowView(view, (bool)request["destroy"], done));

            _bridge.AssertSentExactly("adapty_ui_dismiss_flow_view", request);
        }

        [Test]
        public void DestroyFlowViewSendsTheView()
        {
            var view = CreatedView();
            _bridge.Reply("adapty_ui_destroy_flow_view", BridgeSamples.Json(Module, "ADAPTY_UI_DESTROY_FLOW_VIEW_RESPONSE"));

            BridgeExpect.Succeeds(done => AdaptyUI.DestroyFlowView(view, done));

            _bridge.AssertSentExactly("adapty_ui_destroy_flow_view", BridgeSamples.Get(Module, "ADAPTY_UI_DESTROY_FLOW_VIEW_REQUEST"));
        }

        [TestCase("ADAPTY_UI_SHOW_DIALOG_RESPONSE_PRIMARY", AdaptyUIDialogActionType.Primary)]
        [TestCase("ADAPTY_UI_SHOW_DIALOG_RESPONSE_SECONDARY", AdaptyUIDialogActionType.Secondary)]
        public void ShowDialogSendsTheConfigurationAndDecodesTheAction(string reply, AdaptyUIDialogActionType expected)
        {
            var view = CreatedView();
            var request = BridgeSamples.Get(Module, "ADAPTY_UI_SHOW_DIALOG_REQUEST");
            _bridge.Reply("adapty_ui_show_dialog", BridgeSamples.Json(Module, reply));

            var configuration = request["configuration"];
            var dialog = new AdaptyUIDialogConfiguration()
                .SetTitle((string)configuration["title"])
                .SetContent((string)configuration["content"])
                .SetDefaultActionTitle((string)configuration["default_action_title"])
                .SetSecondaryActionTitle((string)configuration["secondary_action_title"]);
            AdaptyUIDialogActionType? action = null;
            AdaptyError error = null;
            AdaptyUI.ShowDialog(view, dialog, (value, e) => (action, error) = (value, e));

            _bridge.AssertSentExactly("adapty_ui_show_dialog", request);
            Assert.That(error, Is.Null);
            Assert.That(action, Is.EqualTo(expected));
        }

        [Test]
        public void SendAppMessageSendsThePayloadUnderAFreshMessageId()
        {
            var view = CreatedView();
            var request = BridgeSamples.Get(Module, "ADAPTY_UI_SEND_APP_MESSAGE_REQUEST");
            _bridge.Reply("adapty_ui_send_app_message", BridgeSamples.Json(Module, "ADAPTY_UI_SEND_APP_MESSAGE_RESPONSE"));

            BridgeExpect.Succeeds(done => AdaptyUI.SendAppMessage(view, Payload(request), done));

            // Unity makes the message id itself, a new one per message, where RN's sample fixes
            // one: the rest is matched exactly and the id only for being there.
            var sent = (string)_bridge.LastRequest()["message_id"];
            Assert.That(sent, Is.Not.Null.And.Not.Empty);
            var expected = request.DeepClone();
            expected["message_id"] = sent;
            _bridge.AssertSentExactly("adapty_ui_send_app_message", expected);
        }

        [Test]
        public void SendAppMessageErrorReplyIsMappedToAnAdaptyError()
        {
            var view = CreatedView();
            var request = BridgeSamples.Get(Module, "ADAPTY_UI_SEND_APP_MESSAGE_REQUEST");
            var sample = BridgeSamples.Get(Module, "ADAPTY_UI_SEND_APP_MESSAGE_RESPONSE_ERROR");
            _bridge.Reply("adapty_ui_send_app_message", sample.ToString());

            AdaptyError error = null;
            AdaptyUI.SendAppMessage(view, Payload(request), e => error = e);

            BridgeExpect.Error(error, sample);
        }

        [Test]
        public void ALocalizationAskIsAnsweredWithTheSampleAnswer()
        {
            var ask = (JObject)BridgeSamples.Get("events", "EVENT_FLOW_VIEW_DID_ASK_LOCALIZATION").DeepClone();
            var answer = BridgeSamples.Get(Module, "FLOW_VIEW_DID_ANSWER_LOCALIZATION_REQUEST");
            _bridge.Reply(
                "flow_view_did_answer_localization",
                BridgeSamples.Json(Module, "FLOW_VIEW_DID_ANSWER_LOCALIZATION_RESPONSE_SUCCESS")
            );

            IReadOnlyList<string> seenPreferred = null;
            AdaptyUILocalizationSource seenSource = null;
            // The sample's resolver_id is RN's; Unity's ids are minted per create call, so the ask
            // is pointed at one registered here, as CreateFlowView would have.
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

        /// <summary>
        /// The view the create sample's reply decodes to, which every later sample names by id.
        /// </summary>
        private AdaptyUIFlowView CreatedView()
        {
            var request = BridgeSamples.Get(Module, "ADAPTY_UI_CREATE_FLOW_VIEW_REQUEST");
            _bridge.Reply("adapty_ui_create_flow_view", BridgeSamples.Json(Module, "ADAPTY_UI_CREATE_FLOW_VIEW_RESPONSE"));

            AdaptyUIFlowView view = null;
            AdaptyUI.CreateFlowView(
                BridgeExpect.Decode<AdaptyFlow>(request["flow"]),
                new string[0],
                (value, _) => view = value
            );
            Assert.That(view, Is.Not.Null);
            return view;
        }

        private static IReadOnlyDictionary<string, object> StartPayload(JToken request)
        {
            var payload = new Dictionary<string, object>();
            foreach (var entry in (JObject)request["start_payload"])
            {
                payload[entry.Key] = entry.Value.ToObject<object>();
            }

            return payload;
        }

        private static IReadOnlyDictionary<string, object> Payload(JToken request)
        {
            var payload = new Dictionary<string, object>();
            foreach (var entry in (JObject)request["payload"])
            {
                payload[entry.Key] = entry.Value.ToObject<object>();
            }

            return payload;
        }
    }
}

#endif
