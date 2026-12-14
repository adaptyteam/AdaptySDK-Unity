// Same constraint as EventDispatchTests: events are delivered through the dispatcher the no-op
// bridge wires up, which only the Editor configuration compiles in.
#if !UNITY_IOS && !UNITY_ANDROID

using AdaptySDK.TestSupport;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// RN's event samples, <c>events</c> and <c>bridge-samples-event-adapty-handler</c>, delivered
    /// as native code delivers them: the event id and the whole sample, through the dispatcher to
    /// the app's <see cref="IAdaptyEventListener"/>.
    /// </summary>
    [TestFixture]
    public class EventBridgeContractTests
    {
        private const string Events = "events";
        private const string Handler = "bridge-samples-event-adapty-handler";

        private Listener _listener;

        [SetUp]
        public void Setup()
        {
            _listener = new Listener();
            Adapty.SetEventListener(_listener);
        }

        [TearDown]
        public void TearDown() => Adapty.SetEventListener(null);

        /// <summary>
        /// Both samples are in <see cref="BridgeSchemaTests"/>' non-conforming list, and both are
        /// delivered here on purpose, to pin two leniencies of Unity's decoder: a date without
        /// fractional seconds is read (the first sample), and a subscription without
        /// billing_plan_id, which the contract requires, decodes with a null BillingPlan (the
        /// second). A sample missing a key Unity does require is dropped instead, below.
        /// </summary>
        [TestCase(Events, "EVENT_DID_LOAD_LATEST_PROFILE")]
        [TestCase(Handler, "PROFILE_DID_LOAD_LATEST_WITH_PREMIUM")]
        public void ProfileEventReachesTheListener(string module, string name)
        {
            var sample = Deliver(module, name);

            BridgeExpect.Profile(_listener.Profile, sample["profile"]);
        }

        [Test]
        public void PromotedPurchaseEventReachesTheListener()
        {
            var sample = Deliver(Events, "EVENT_DID_RECEIVE_PROMOTED_PURCHASE");

            var product = _listener.PromotedProduct;
            var expected = sample["product"];
            Assert.That(product, Is.Not.Null);
            Assert.That(product.VendorProductId, Is.EqualTo((string)expected["vendor_product_id"]));
            Assert.That(product.LocalizedTitle, Is.EqualTo((string)expected["localized_title"]));
            Assert.That(product.LocalizedDescription, Is.EqualTo((string)expected["localized_description"]));
            Assert.That(product.IsFamilyShareable, Is.EqualTo((bool)expected["is_family_shareable"]));
            Assert.That(product.Price.Amount, Is.EqualTo((double)expected["price"]["amount"]));
            Assert.That(product.Price.CurrencyCode, Is.EqualTo((string)expected["price"]["currency_code"]));
            Assert.That(product.Price.LocalizedString, Is.EqualTo((string)expected["price"]["localized_string"]));
        }

        [Test]
        public void InstallationDetailsSuccessEventReachesTheListener()
        {
            var sample = Deliver(Handler, "INSTALLATION_DETAILS_SUCCESS");

            BridgeExpect.InstallationDetails(_listener.InstallationDetails, sample["details"]);
        }

        [Test]
        public void InstallationDetailsFailEventReachesTheListener()
        {
            var sample = Deliver(Handler, "INSTALLATION_DETAILS_FAIL");

            BridgeExpect.Error(_listener.InstallationError, sample);
        }

        /// <summary>
        /// RN's sample leaves out is_test_user and timestamp, which the contract requires and
        /// native always sends (see <see cref="BridgeSchemaTests"/>). Unity decodes strictly, so
        /// the event is logged and dropped rather than handed over half-built, and nothing throws.
        /// </summary>
        [Test]
        public void ProfileEventWithoutTheRequiredKeysIsDropped()
        {
            Deliver(Handler, "PROFILE_DID_LOAD_LATEST_EMPTY");

            Assert.That(_listener.Profile, Is.Null);
        }

        private static JToken Deliver(string module, string name)
        {
            var sample = BridgeSamples.Get(module, name);
            Adapty.OnMessage((string)sample["id"], sample.ToString());
            return sample;
        }

        private sealed class Listener : IAdaptyEventListener
        {
            internal AdaptyProfile Profile;
            internal AdaptyPromotedProduct PromotedProduct;
            internal AdaptyInstallationDetails InstallationDetails;
            internal AdaptyError InstallationError;

            public void OnLoadLatestProfile(AdaptyProfile profile) => Profile = profile;

            public void OnReceivePromotedPurchase(AdaptyPromotedProduct product) => PromotedProduct = product;

            public void OnInstallationDetailsSuccess(AdaptyInstallationDetails details) => InstallationDetails = details;

            public void OnInstallationDetailsFail(AdaptyError error) => InstallationError = error;
        }
    }
}

#endif
