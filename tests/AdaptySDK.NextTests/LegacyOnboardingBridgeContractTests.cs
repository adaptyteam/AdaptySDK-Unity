// Same bridge constraint as TransportTests: the requests are captured behind the no-op bridge,
// which only the Editor configuration compiles in.
#if !UNITY_IOS && !UNITY_ANDROID

using System;
using AdaptySDK.Serialization;
using AdaptySDK.TestSupport;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// The legacy onboarding half of <see cref="BridgeContractTests"/>: the RN SDK's samples for
    /// get_onboarding and the onboarding view methods, against Unity's deprecated API.
    /// </summary>
    /// <remarks>
    /// Unity's defaults differ from RN's in three places. The short <c>GetOnboarding</c> overload
    /// sends no load_timeout and no fetch_policy, where RN sends 5 seconds and
    /// reload_revalidating_cache_data; the short <c>GetOnboardingForDefaultAudience</c> overload
    /// sends no fetch_policy, where RN sends reload_revalidating_cache_data; and the short
    /// <c>CreateOnboardingView</c> overload opens links in the external browser (browser_out_app),
    /// where RN defaults to browser_in_app. The sample tests pass every argument, so they match
    /// RN's request exactly; the three <c>...DefaultsDifferFromRN</c> tests pin Unity's own
    /// defaults, so changing any of them is a decision rather than an accident.
    ///
    /// Every request here is matched exactly except create_onboarding_view, where Unity hands the
    /// onboarding back with <c>is_tracking_purchases: false</c> inside its placement: the contract's
    /// default, which RN's sample leaves out.
    /// </remarks>
    [TestFixture]
    [Obsolete("Covers the legacy onboarding API, which is deprecated in favor of Flows.")]
    public class LegacyOnboardingBridgeContractTests
    {
        private const string Module = "onboarding";
        private const string UiModule = "ui-methods";

        private readonly BridgeRecorder _bridge = new BridgeRecorder();

        [SetUp]
        public void Setup() => _bridge.Install();

        [TearDown]
        public void TearDown() => BridgeRecorder.Uninstall();

        [Test]
        public void GetOnboardingSendsTheRequestAndDecodesTheOnboarding()
        {
            var reply = BridgeSamples.Get(Module, "GET_ONBOARDING_RESPONSE");
            _bridge.Reply("get_onboarding", reply.ToString());

            AdaptyOnboarding onboarding = null;
            AdaptyError error = null;
            Adapty.GetOnboarding(
                "test_onboarding_placement",
                null,
                AdaptyPlacementFetchPolicy.ReloadRevalidatingCacheData,
                TimeSpan.FromSeconds(5),
                (value, e) => (onboarding, error) = (value, e)
            );

            _bridge.AssertSentExactly("get_onboarding", BridgeSamples.Get(Module, "GET_ONBOARDING_REQUEST"));
            Assert.That(error, Is.Null);
            AssertOnboardingMatchesSample(onboarding, reply["success"]);
        }

        [Test]
        public void GetOnboardingSendsTheLocaleWhenGiven()
        {
            _bridge.Reply("get_onboarding", BridgeSamples.Json(Module, "GET_ONBOARDING_RESPONSE"));

            Adapty.GetOnboarding(
                "test_onboarding_placement",
                "ru",
                AdaptyPlacementFetchPolicy.ReloadRevalidatingCacheData,
                TimeSpan.FromSeconds(5),
                (_, __) => { }
            );

            var sample = BridgeSamples.Get(Module, "GET_ONBOARDING_REQUEST");
            sample["locale"] = "ru";
            _bridge.AssertSentExactly("get_onboarding", sample);
        }

        [Test]
        public void ShortGetOnboardingDefaultsDifferFromRN()
        {
            _bridge.Reply("get_onboarding", BridgeSamples.Json(Module, "GET_ONBOARDING_RESPONSE"));

            Adapty.GetOnboarding("test_onboarding_placement", (_, __) => { });

            var sample = BridgeSamples.Get(Module, "GET_ONBOARDING_REQUEST");
            Assert.That((double)sample["load_timeout"], Is.EqualTo(5));
            Assert.That((string)sample["fetch_policy"]["type"], Is.EqualTo("reload_revalidating_cache_data"));
            var request = _bridge.LastRequest();
            Assert.That((string)request["placement_id"], Is.EqualTo("test_onboarding_placement"));
            Assert.That(request.ContainsKey("load_timeout"), Is.False, "RN sends 5 seconds here; Unity sends none");
            Assert.That(request.ContainsKey("fetch_policy"), Is.False, "RN sends reload_revalidating_cache_data here; Unity sends none");
        }

        [Test]
        public void GetOnboardingForDefaultAudienceSendsTheRequest()
        {
            var reply = BridgeSamples.Get(Module, "GET_ONBOARDING_RESPONSE");
            _bridge.Reply("get_onboarding_for_default_audience", reply.ToString());

            AdaptyOnboarding onboarding = null;
            AdaptyError error = null;
            Adapty.GetOnboardingForDefaultAudience(
                "test_onboarding_placement",
                null,
                AdaptyPlacementFetchPolicy.ReloadRevalidatingCacheData,
                (value, e) => (onboarding, error) = (value, e)
            );

            _bridge.AssertSentExactly(
                "get_onboarding_for_default_audience",
                BridgeSamples.Get(Module, "GET_ONBOARDING_FOR_DEFAULT_AUDIENCE_REQUEST")
            );
            Assert.That(error, Is.Null);
            AssertOnboardingMatchesSample(onboarding, reply["success"]);
        }

        [Test]
        public void ShortGetOnboardingForDefaultAudienceDefaultsDifferFromRN()
        {
            _bridge.Reply("get_onboarding_for_default_audience", BridgeSamples.Json(Module, "GET_ONBOARDING_RESPONSE"));

            Adapty.GetOnboardingForDefaultAudience("test_onboarding_placement", (_, __) => { });

            var sample = BridgeSamples.Get(Module, "GET_ONBOARDING_FOR_DEFAULT_AUDIENCE_REQUEST");
            Assert.That((string)sample["fetch_policy"]["type"], Is.EqualTo("reload_revalidating_cache_data"));
            var request = _bridge.LastRequest();
            Assert.That((string)request["placement_id"], Is.EqualTo("test_onboarding_placement"));
            Assert.That(request.ContainsKey("fetch_policy"), Is.False, "RN sends reload_revalidating_cache_data here; Unity sends none");
        }

        [Test]
        public void CreateOnboardingViewSendsTheOnboardingBackAndDecodesTheView()
        {
            var requestSample = BridgeSamples.Get(UiModule, "ADAPTY_UI_CREATE_ONBOARDING_VIEW_REQUEST");
            var onboarding = AdaptyJson.Deserialize<AdaptyOnboarding>(requestSample["onboarding"].ToString());
            var reply = BridgeSamples.Get(UiModule, "ADAPTY_UI_CREATE_ONBOARDING_VIEW_RESPONSE");
            _bridge.Reply("adapty_ui_create_onboarding_view", reply.ToString());

            AdaptyUIOnboardingView view = null;
            AdaptyError error = null;
            AdaptyUI.CreateOnboardingView(
                onboarding,
                AdaptyWebPresentation.InAppBrowser,
                (value, e) => (view, error) = (value, e)
            );

            // Partial: Unity adds is_tracking_purchases, the contract's default, to the placement.
            _bridge.AssertSent("adapty_ui_create_onboarding_view", requestSample);
            Assert.That(
                (bool)_bridge.LastRequest()["onboarding"]["placement"]["is_tracking_purchases"],
                Is.False
            );
            Assert.That(error, Is.Null);
            Assert.That(view, Is.Not.Null);
            Assert.That(view.Id, Is.EqualTo((string)reply["success"]["id"]));
            Assert.That(view.PlacementId, Is.EqualTo((string)reply["success"]["placement_id"]));
            Assert.That(view.PaywallVariationId, Is.EqualTo((string)reply["success"]["variation_id"]));
        }

        [Test]
        public void ShortCreateOnboardingViewDefaultsDifferFromRN()
        {
            var requestSample = BridgeSamples.Get(UiModule, "ADAPTY_UI_CREATE_ONBOARDING_VIEW_REQUEST");
            var onboarding = AdaptyJson.Deserialize<AdaptyOnboarding>(requestSample["onboarding"].ToString());
            _bridge.Reply(
                "adapty_ui_create_onboarding_view",
                BridgeSamples.Json(UiModule, "ADAPTY_UI_CREATE_ONBOARDING_VIEW_RESPONSE")
            );

            AdaptyUI.CreateOnboardingView(onboarding, (_, __) => { });

            Assert.That((string)requestSample["external_urls_presentation"], Is.EqualTo("browser_in_app"));
            Assert.That(
                (string)_bridge.LastRequest()["external_urls_presentation"],
                Is.EqualTo("browser_out_app"),
                "RN defaults to browser_in_app; Unity's short overload to the external browser"
            );
        }

        [Test]
        public void PresentOnboardingViewSendsTheViewIdAndStyle()
        {
            _bridge.Reply(
                "adapty_ui_present_onboarding_view",
                BridgeSamples.Json(UiModule, "ADAPTY_UI_PRESENT_ONBOARDING_VIEW_RESPONSE")
            );

            AdaptyError error = null;
            var called = false;
            AdaptyUI.PresentOnboardingView(
                View(),
                AdaptyUIIOSPresentationStyle.PageSheet,
                e => (called, error) = (true, e)
            );

            _bridge.AssertSentExactly(
                "adapty_ui_present_onboarding_view",
                BridgeSamples.Get(UiModule, "ADAPTY_UI_PRESENT_ONBOARDING_VIEW_REQUEST")
            );
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        [Test]
        public void DismissOnboardingViewSendsTheViewIdWithoutDestroying()
        {
            _bridge.Reply(
                "adapty_ui_dismiss_onboarding_view",
                BridgeSamples.Json(UiModule, "ADAPTY_UI_DISMISS_ONBOARDING_VIEW_RESPONSE")
            );

            AdaptyError error = null;
            var called = false;
            AdaptyUI.DismissOnboardingView(View(), e => (called, error) = (true, e));

            _bridge.AssertSentExactly(
                "adapty_ui_dismiss_onboarding_view",
                BridgeSamples.Get(UiModule, "ADAPTY_UI_DISMISS_ONBOARDING_VIEW_REQUEST")
            );
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        /// <summary>
        /// Every public member an onboarding reply fills, against the reply itself. The builder's
        /// config_url is private; the create-view round trip is what shows it survives.
        /// </summary>
        private static void AssertOnboardingMatchesSample(AdaptyOnboarding onboarding, Newtonsoft.Json.Linq.JToken sample)
        {
            Assert.That(onboarding, Is.Not.Null);
            BridgeContractTests.AssertPlacementMatchesSample(onboarding.Placement, sample["placement"]);
            Assert.That(onboarding.OnboardingId, Is.EqualTo((string)sample["onboarding_id"]));
            Assert.That(onboarding.Name, Is.EqualTo((string)sample["onboarding_name"]));
            Assert.That(onboarding.VariationId, Is.EqualTo((string)sample["variation_id"]));
            Assert.That(sample["remote_config"], Is.Null, "the sample has no remote_config; compare it once it does");
            Assert.That(onboarding.RemoteConfig, Is.Null);
        }

        private static AdaptyUIOnboardingView View() =>
            AdaptyJson.Deserialize<AdaptyUIOnboardingView>(
                BridgeSamples.Get(UiModule, "ADAPTY_UI_CREATE_ONBOARDING_VIEW_RESPONSE")["success"].ToString()
            );
    }
}

#endif
