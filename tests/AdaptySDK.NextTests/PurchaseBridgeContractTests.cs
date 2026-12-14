// Same bridge constraint as TransportTests: the requests are captured behind the no-op bridge,
// which only the Editor configuration compiles in.
#if !UNITY_IOS && !UNITY_ANDROID

using System.Linq;
using AdaptySDK.TestSupport;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// The purchase calls against RN's <c>purchase</c> samples: make_purchase, restore_purchases,
    /// report_transaction and make_promoted_purchase.
    /// </summary>
    [TestFixture]
    public class PurchaseBridgeContractTests
    {
        private const string Module = "purchase";

        private readonly BridgeRecorder _bridge = new BridgeRecorder();

        [SetUp]
        public void Setup() => _bridge.Install();

        [TearDown]
        public void TearDown() => BridgeRecorder.Uninstall();

        [Test]
        public void MakePurchaseSendsTheProductAndDecodesASuccess()
        {
            var request = BridgeSamples.Get(Module, "MAKE_PURCHASE_REQUEST");
            var reply = BridgeSamples.Get(Module, "MAKE_PURCHASE_RESPONSE_SUCCESS");
            // Index 1 is the fixture's product without a subscription, as RN's sample has none;
            // the subscription form of the request is pinned by RequestParityTests.PaywallProduct.
            var product = BridgeExpect.Model<AdaptyPaywallProduct>("products-full", request["product"], index: 1);
            _bridge.Reply("make_purchase", reply.ToString());

            AdaptyPurchaseResult result = null;
            AdaptyError error = null;
            Adapty.MakePurchase(product, (value, e) => (result, error) = (value, e));

            _bridge.AssertSentExactly("make_purchase", request);
            Assert.That(error, Is.Null);
            Assert.That(result.Type, Is.EqualTo(AdaptyPurchaseResultType.Success));
            BridgeExpect.Profile(result.Profile, reply["success"]["profile"]);
        }

        [Test]
        public void MakePurchaseDecodesACancellation()
        {
            var request = BridgeSamples.Get(Module, "MAKE_PURCHASE_REQUEST");
            var product = BridgeExpect.Model<AdaptyPaywallProduct>("products-full", request["product"], index: 1);
            _bridge.Reply("make_purchase", BridgeSamples.Json(Module, "MAKE_PURCHASE_RESPONSE_CANCELLED"));

            AdaptyPurchaseResult result = null;
            AdaptyError error = null;
            Adapty.MakePurchase(product, (value, e) => (result, error) = (value, e));

            Assert.That(error, Is.Null);
            Assert.That(result.Type, Is.EqualTo(AdaptyPurchaseResultType.UserCancelled));
            Assert.That(result.Profile, Is.Null);
        }

        [Test]
        public void RestorePurchasesSendsTheBareRequestAndDecodesTheProfile()
        {
            var reply = BridgeSamples.Get(Module, "RESTORE_PURCHASES_RESPONSE_WITH_PREMIUM");
            _bridge.Reply("restore_purchases", reply.ToString());

            AdaptyProfile profile = null;
            AdaptyError error = null;
            Adapty.RestorePurchases((value, e) => (profile, error) = (value, e));

            _bridge.AssertSentExactly("restore_purchases", BridgeSamples.Get(Module, "RESTORE_PURCHASES_REQUEST"));
            Assert.That(error, Is.Null);
            BridgeExpect.Profile(profile, reply["success"]);
        }

        [Test]
        public void ReportTransactionSendsTheTransactionId()
        {
            _bridge.Reply("report_transaction", BridgeSamples.Json(Module, "REPORT_TRANSACTION_RESPONSE_SUCCESS"));
            var sample = BridgeSamples.Get(Module, "REPORT_TRANSACTION_REQUEST");

            BridgeExpect.Succeeds(done => Adapty.ReportTransaction((string)sample["transaction_id"], done));

            _bridge.AssertSentExactly("report_transaction", sample);
        }

        [Test]
        public void ReportTransactionSendsTheVariationId()
        {
            _bridge.Reply("report_transaction", BridgeSamples.Json(Module, "REPORT_TRANSACTION_RESPONSE_SUCCESS"));
            var sample = BridgeSamples.Get(Module, "REPORT_TRANSACTION_REQUEST_WITH_VARIATION");

            BridgeExpect.Succeeds(done => Adapty.ReportTransaction((string)sample["transaction_id"], (string)sample["variation_id"], done));

            _bridge.AssertSentExactly("report_transaction", sample);
        }

        [Test]
        public void ReportTransactionSendsTheJwsInTheEditorAsOnIOS()
        {
            _bridge.Reply("report_transaction", BridgeSamples.Json(Module, "REPORT_TRANSACTION_RESPONSE_SUCCESS"));
            var sample = BridgeSamples.Get(Module, "REPORT_TRANSACTION_REQUEST_WITH_JWS");

            BridgeExpect.Succeeds(done => Adapty.ReportTransaction(
                (string)sample["transaction_id"],
                (string)sample["variation_id"],
                (string)sample["apple_jws_transaction"],
                done
            ));

            _bridge.AssertSentExactly("report_transaction", sample);
        }

        [Test]
        public void MakePromotedPurchaseSendsTheProductAndDecodesASuccess()
        {
            var request = BridgeSamples.Get(Module, "MAKE_PROMOTED_PURCHASE_REQUEST");
            var reply = BridgeSamples.Get(Module, "MAKE_PROMOTED_PURCHASE_RESPONSE_SUCCESS");
            var product = BridgeExpect.Model<AdaptyPromotedProduct>(
                "promoted-product-full",
                request["product"],
                drop: new[] { "payload_data", "subscription.offer" }
            );
            _bridge.Reply("make_promoted_purchase", reply.ToString());

            AdaptyPurchaseResult result = null;
            AdaptyError error = null;
            Adapty.MakePromotedPurchase(product, (value, e) => (result, error) = (value, e));

            // The sample's subscription holds pricing_terms alone, which Unity reads and hands
            // back on iOS only (the contract marks it so). This leg is the Editor, where there is
            // then nothing to send under subscription, so the rest of the request is matched here
            // and the iOS form is pinned by RequestParityTests.PromotedProduct's iOS snapshot.
            Assert.That(
                ((Newtonsoft.Json.Linq.JObject)request["product"]["subscription"]).Properties().Select(p => p.Name),
                Is.EqualTo(new[] { "pricing_terms" })
            );
            var editorRequest = request.DeepClone();
            editorRequest["product"]["subscription"].Parent.Remove();
            _bridge.AssertSentExactly("make_promoted_purchase", editorRequest);
            Assert.That(error, Is.Null);
            Assert.That(result.Type, Is.EqualTo(AdaptyPurchaseResultType.Success));
            BridgeExpect.Profile(result.Profile, reply["success"]["profile"]);
        }
    }
}

#endif
