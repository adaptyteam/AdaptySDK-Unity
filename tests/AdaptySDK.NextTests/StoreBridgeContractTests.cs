// Same bridge constraint as TransportTests: the requests are captured behind the no-op bridge,
// which only the Editor configuration compiles in. These calls are iOS-only, and the Editor sends
// them as iOS does.
#if !UNITY_IOS && !UNITY_ANDROID

using System.Collections.Generic;
using System.Linq;
using AdaptySDK.TestSupport;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// The App Store calls against RN's <c>ios-specific</c> and <c>store-messages</c> samples:
    /// present_code_redemption_sheet, update_collecting_refund_data_consent,
    /// update_refund_preference, get_server_refund_saver_settings, get_pending_store_message_types
    /// and show_store_messages.
    /// </summary>
    [TestFixture]
    public class StoreBridgeContractTests
    {
        private const string IOS = "ios-specific";
        private const string Messages = "store-messages";

        private readonly BridgeRecorder _bridge = new BridgeRecorder();

        [SetUp]
        public void Setup() => _bridge.Install();

        [TearDown]
        public void TearDown() => BridgeRecorder.Uninstall();

        [Test]
        public void PresentCodeRedemptionSheetSendsTheBareRequest()
        {
            _bridge.Reply("present_code_redemption_sheet", BridgeSamples.Json(IOS, "PRESENT_CODE_REDEMPTION_SHEET_RESPONSE"));

            BridgeExpect.Succeeds(done => Adapty.PresentCodeRedemptionSheet(done));

            _bridge.AssertSentExactly("present_code_redemption_sheet", BridgeSamples.Get(IOS, "PRESENT_CODE_REDEMPTION_SHEET_REQUEST"));
        }

        [Test]
        public void UpdateCollectingRefundDataConsentSendsTheConsent()
        {
            var request = BridgeSamples.Get(IOS, "UPDATE_COLLECTING_REFUND_DATA_CONSENT_REQUEST");
            _bridge.Reply(
                "update_collecting_refund_data_consent",
                BridgeSamples.Json(IOS, "UPDATE_COLLECTING_REFUND_DATA_CONSENT_RESPONSE_SUCCESS")
            );

            BridgeExpect.Succeeds(done => Adapty.UpdateAppStoreCollectingRefundDataConsent((bool)request["consent"], done));

            _bridge.AssertSentExactly("update_collecting_refund_data_consent", request);
        }

        [Test]
        public void UpdateRefundPreferenceSendsThePreference()
        {
            var request = BridgeSamples.Get(IOS, "UPDATE_REFUND_PREFERENCE_REQUEST");
            Assert.That((string)request["refund_preference"], Is.EqualTo("grant"), "the sample should grant");
            _bridge.Reply("update_refund_preference", BridgeSamples.Json(IOS, "UPDATE_REFUND_PREFERENCE_RESPONSE_SUCCESS"));

            BridgeExpect.Succeeds(done => Adapty.UpdateAppStoreRefundPreference(AdaptyRefundPreference.Grant, done));

            _bridge.AssertSentExactly("update_refund_preference", request);
        }

        [Test]
        public void GetServerRefundSaverSettingsSendsTheBareRequestAndDecodesTheSettings()
        {
            var reply = BridgeSamples.Get(IOS, "GET_SERVER_REFUND_SAVER_SETTINGS_RESPONSE_SUCCESS");
            _bridge.Reply("get_server_refund_saver_settings", reply.ToString());

            AdaptyRefundSaverSettings settings = null;
            AdaptyError error = null;
            Adapty.GetServerRefundSaverSettings((value, e) => (settings, error) = (value, e));

            _bridge.AssertSentExactly(
                "get_server_refund_saver_settings",
                BridgeSamples.Get(IOS, "GET_SERVER_REFUND_SAVER_SETTINGS_REQUEST")
            );
            Assert.That(error, Is.Null);
            // The sample leaves the consent out: never set by the app.
            Assert.That(reply["success"]["collecting_refund_data_consent"], Is.Null, "the sample should leave the consent out");
            Assert.That(settings.CollectingRefundDataConsent, Is.Null);
            Assert.That(
                settings.AppDefaultCollectingRefundDataConsent,
                Is.EqualTo((bool)reply["success"]["collecting_refund_data_default"])
            );
            Assert.That(settings.RefundPreference.RawValue, Is.EqualTo((string)reply["success"]["refund_preference"]));
            Assert.That(settings.RefundPreference, Is.EqualTo(AdaptyRefundPreference.GrantProrated));
        }

        [Test]
        public void GetServerRefundSaverSettingsErrorReplyIsMappedToAnAdaptyError()
        {
            var sample = BridgeSamples.Get(IOS, "GET_SERVER_REFUND_SAVER_SETTINGS_RESPONSE_ERROR");
            _bridge.Reply("get_server_refund_saver_settings", sample.ToString());

            AdaptyRefundSaverSettings settings = null;
            AdaptyError error = null;
            Adapty.GetServerRefundSaverSettings((value, e) => (settings, error) = (value, e));

            Assert.That(settings, Is.Null);
            BridgeExpect.Error(error, sample);
        }

        [Test]
        public void GetPendingStoreMessageTypesDecodesKnownAndUnknownTypes()
        {
            var reply = BridgeSamples.Get(Messages, "GET_PENDING_STORE_MESSAGE_TYPES_RESPONSE");
            _bridge.Reply("get_pending_store_message_types", reply.ToString());

            IReadOnlyList<AdaptyStoreMessageType> types = null;
            AdaptyError error = null;
            Adapty.GetPendingStoreMessageTypes((value, e) => (types, error) = (value, e));

            _bridge.AssertSentExactly(
                "get_pending_store_message_types",
                BridgeSamples.Get(Messages, "GET_PENDING_STORE_MESSAGE_TYPES_REQUEST")
            );
            Assert.That(error, Is.Null);
            // The sample has a raw StoreKit value next to a named one: both come back as sent.
            Assert.That(types.Select(t => t.RawValue), Is.EqualTo(reply["success"].Select(v => (string)v)));
            Assert.That(types[0], Is.EqualTo(AdaptyStoreMessageType.BillingIssue));
        }

        [Test]
        public void ShowStoreMessagesWithoutAFilterSendsTheBareRequest()
        {
            _bridge.Reply("show_store_messages", BridgeSamples.Json(Messages, "SHOW_STORE_MESSAGES_RESPONSE"));

            BridgeExpect.Succeeds(done => Adapty.ShowStoreMessages(done));

            _bridge.AssertSentExactly("show_store_messages", BridgeSamples.Get(Messages, "SHOW_STORE_MESSAGES_REQUEST"));
        }

        [Test]
        public void ShowStoreMessagesSendsTheFilter()
        {
            var request = BridgeSamples.Get(Messages, "SHOW_STORE_MESSAGES_REQUEST_WITH_FILTER");
            _bridge.Reply("show_store_messages", BridgeSamples.Json(Messages, "SHOW_STORE_MESSAGES_RESPONSE"));

            var filter = request["filter"].Select(v => new AdaptyStoreMessageType((string)v)).ToList();
            BridgeExpect.Succeeds(done => Adapty.ShowStoreMessages(filter, done));

            _bridge.AssertSentExactly("show_store_messages", request);
        }

        [Test]
        public void ShowStoreMessagesInProgressReplyIsMappedToAnAdaptyError()
        {
            var sample = BridgeSamples.Get(Messages, "SHOW_STORE_MESSAGES_RESPONSE_IN_PROGRESS");
            _bridge.Reply("show_store_messages", sample.ToString());

            AdaptyError error = null;
            Adapty.ShowStoreMessages(e => error = e);

            BridgeExpect.Error(error, sample);
        }
    }
}

#endif
