// Same bridge constraint as TransportTests: the requests are captured behind the no-op bridge,
// which only the Editor configuration compiles in.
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
    /// The flow view calls against RN's <c>ui-methods</c> samples: create, present, dismiss,
    /// destroy, show_dialog and send_app_message. Every call after create is made on the view the
    /// create reply decoded, as an app would.
    /// </summary>
    [TestFixture]
    public class FlowViewBridgeContractTests
    {
        private const string Module = "ui-methods";

        private readonly BridgeRecorder _bridge = new BridgeRecorder();

        [SetUp]
        public void Setup() => _bridge.Install();

        [TearDown]
        public void TearDown() => BridgeRecorder.Uninstall();

        [Test]
        public void CreateFlowViewSendsTheFlowAndItsParametersAndDecodesTheView()
        {
            var request = BridgeSamples.Get(Module, "ADAPTY_UI_CREATE_FLOW_VIEW_REQUEST");
            var reply = BridgeSamples.Get(Module, "ADAPTY_UI_CREATE_FLOW_VIEW_RESPONSE");
            _bridge.Reply("adapty_ui_create_flow_view", reply.ToString());

            var flow = AdaptyJson.Deserialize<AdaptyFlow>(request["flow"].ToString());
            var parameters = new AdaptyUICreateFlowViewParameters()
                .SetPreloadProducts((bool)request["preload_products"])
                .SetLoadTimeout(TimeSpan.FromSeconds((double)request["load_timeout"]))
                .SetEnableSafeAreaPaddings((bool)request["enable_safe_area_paddings"]);
            AdaptyUIFlowView view = null;
            AdaptyError error = null;
            AdaptyUI.CreateFlowView(flow, parameters, (value, e) => (view, error) = (value, e));

            _bridge.AssertSentExactly("adapty_ui_create_flow_view", WithUnityFlowDefaults(request));
            Assert.That(error, Is.Null);
            Assert.That(view.Id, Is.EqualTo((string)reply["success"]["id"]));
            Assert.That(view.PlacementId, Is.EqualTo((string)reply["success"]["placement_id"]));
            Assert.That(view.VariationId, Is.EqualTo((string)reply["success"]["variation_id"]));
        }

        [TestCase("ADAPTY_UI_PRESENT_FLOW_VIEW_REQUEST_FULL_SCREEN", AdaptyUIIOSPresentationStyle.FullScreen)]
        [TestCase("ADAPTY_UI_PRESENT_FLOW_VIEW_REQUEST_PAGE_SHEET", AdaptyUIIOSPresentationStyle.PageSheet)]
        public void PresentFlowViewSendsTheViewAndThePresentationStyle(string sample, AdaptyUIIOSPresentationStyle style)
        {
            var view = CreatedView();
            _bridge.Reply("adapty_ui_present_flow_view", BridgeSamples.Json(Module, "ADAPTY_UI_PRESENT_FLOW_VIEW_RESPONSE"));

            AdaptyError error = null;
            var called = false;
            AdaptyUI.PresentFlowView(view, style, e => (called, error) = (true, e));

            _bridge.AssertSentExactly("adapty_ui_present_flow_view", BridgeSamples.Get(Module, sample));
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        [Test]
        public void PresentFlowViewIsFullScreenByDefault()
        {
            var view = CreatedView();
            _bridge.Reply("adapty_ui_present_flow_view", BridgeSamples.Json(Module, "ADAPTY_UI_PRESENT_FLOW_VIEW_RESPONSE"));

            view.Present(_ => { });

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

            AdaptyError error = null;
            var called = false;
            AdaptyUI.DismissFlowView(view, (bool)request["destroy"], e => (called, error) = (true, e));

            _bridge.AssertSentExactly("adapty_ui_dismiss_flow_view", request);
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        [Test]
        public void DestroyFlowViewSendsTheView()
        {
            var view = CreatedView();
            _bridge.Reply("adapty_ui_destroy_flow_view", BridgeSamples.Json(Module, "ADAPTY_UI_DESTROY_FLOW_VIEW_RESPONSE"));

            AdaptyError error = null;
            var called = false;
            AdaptyUI.DestroyFlowView(view, e => (called, error) = (true, e));

            _bridge.AssertSentExactly("adapty_ui_destroy_flow_view", BridgeSamples.Get(Module, "ADAPTY_UI_DESTROY_FLOW_VIEW_REQUEST"));
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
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

            AdaptyError error = null;
            var called = false;
            AdaptyUI.SendAppMessage(view, Payload(request), e => (called, error) = (true, e));

            // Unity makes the message id itself, a new one per message, where RN's sample fixes
            // one: the rest is matched exactly and the id only for being there.
            var sent = (string)_bridge.LastRequest()["message_id"];
            Assert.That(sent, Is.Not.Null.And.Not.Empty);
            var expected = request.DeepClone();
            expected["message_id"] = sent;
            _bridge.AssertSentExactly("adapty_ui_send_app_message", expected);
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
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

        /// <summary>
        /// The view the create sample's reply decodes to, which every later sample names by id.
        /// </summary>
        private AdaptyUIFlowView CreatedView()
        {
            var request = BridgeSamples.Get(Module, "ADAPTY_UI_CREATE_FLOW_VIEW_REQUEST");
            _bridge.Reply("adapty_ui_create_flow_view", BridgeSamples.Json(Module, "ADAPTY_UI_CREATE_FLOW_VIEW_RESPONSE"));

            AdaptyUIFlowView view = null;
            AdaptyUI.CreateFlowView(
                AdaptyJson.Deserialize<AdaptyFlow>(request["flow"].ToString()),
                null,
                (value, _) => view = value
            );
            Assert.That(view, Is.Not.Null);
            return view;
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

        /// <summary>
        /// The sample with the two flow keys Unity always writes and RN leaves out when empty, as
        /// in <see cref="FlowBridgeContractTests"/>.
        /// </summary>
        private static JToken WithUnityFlowDefaults(JToken request) => FlowBridgeContractTests.WithUnityDefaults(request);
    }
}

#endif
