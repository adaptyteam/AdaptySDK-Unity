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
    /// Unity's defaults differ from RN's in two places, so these tests pass every argument rather
    /// than pin a default: the short <c>GetOnboarding</c> overload sends no load_timeout and no
    /// fetch_policy (RN sends 5 seconds and reload_revalidating_cache_data), and
    /// <c>CreateOnboardingView</c> has no default presentation at all (RN defaults to
    /// browser_in_app).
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
            _bridge.Reply("get_onboarding", BridgeSamples.Json(Module, "GET_ONBOARDING_RESPONSE"));

            AdaptyOnboarding onboarding = null;
            AdaptyError error = null;
            Adapty.GetOnboarding(
                "test_onboarding_placement",
                null,
                AdaptyPlacementFetchPolicy.ReloadRevalidatingCacheData,
                TimeSpan.FromSeconds(5),
                (value, e) => (onboarding, error) = (value, e)
            );

            _bridge.AssertSent("get_onboarding", BridgeSamples.Get(Module, "GET_ONBOARDING_REQUEST"));
            Assert.That(error, Is.Null);
            Assert.That(onboarding, Is.Not.Null);
            Assert.That(onboarding.OnboardingId, Is.EqualTo("onboarding_123"));
            Assert.That(onboarding.VariationId, Is.EqualTo("onboarding_variation_456"));
            Assert.That(onboarding.Name, Is.EqualTo("test_onboarding_placement"));
            Assert.That(onboarding.Placement.Id, Is.EqualTo("test_onboarding_placement"));
            Assert.That(onboarding.Placement.AudienceName, Is.EqualTo("all_users"));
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

            _bridge.AssertSent("get_onboarding", BridgeSamples.Get(Module, "GET_ONBOARDING_REQUEST"));
            Assert.That((string)_bridge.LastRequest()["locale"], Is.EqualTo("ru"));
        }

        [Test]
        public void GetOnboardingForDefaultAudienceSendsTheRequest()
        {
            _bridge.Reply("get_onboarding_for_default_audience", BridgeSamples.Json(Module, "GET_ONBOARDING_RESPONSE"));

            AdaptyOnboarding onboarding = null;
            AdaptyError error = null;
            Adapty.GetOnboardingForDefaultAudience(
                "test_onboarding_placement",
                null,
                AdaptyPlacementFetchPolicy.ReloadRevalidatingCacheData,
                (value, e) => (onboarding, error) = (value, e)
            );

            _bridge.AssertSent(
                "get_onboarding_for_default_audience",
                BridgeSamples.Get(Module, "GET_ONBOARDING_FOR_DEFAULT_AUDIENCE_REQUEST")
            );
            Assert.That(error, Is.Null);
            Assert.That(onboarding.OnboardingId, Is.EqualTo("onboarding_123"));
        }

        [Test]
        public void CreateOnboardingViewSendsTheOnboardingBackAndDecodesTheView()
        {
            var requestSample = BridgeSamples.Get(UiModule, "ADAPTY_UI_CREATE_ONBOARDING_VIEW_REQUEST");
            var onboarding = AdaptyJson.Deserialize<AdaptyOnboarding>(requestSample["onboarding"].ToString());
            _bridge.Reply(
                "adapty_ui_create_onboarding_view",
                BridgeSamples.Json(UiModule, "ADAPTY_UI_CREATE_ONBOARDING_VIEW_RESPONSE")
            );

            AdaptyUIOnboardingView view = null;
            AdaptyError error = null;
            AdaptyUI.CreateOnboardingView(
                onboarding,
                AdaptyWebPresentation.InAppBrowser,
                (value, e) => (view, error) = (value, e)
            );

            _bridge.AssertSent("adapty_ui_create_onboarding_view", requestSample);
            Assert.That(error, Is.Null);
            Assert.That(view, Is.Not.Null);
            Assert.That(view.Id, Is.EqualTo("mock_onboarding_view_789"));
            Assert.That(view.PlacementId, Is.EqualTo("test_onboarding_placement"));
            Assert.That(view.PaywallVariationId, Is.EqualTo("onboarding_variation_456"));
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

            _bridge.AssertSent(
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

            _bridge.AssertSent(
                "adapty_ui_dismiss_onboarding_view",
                BridgeSamples.Get(UiModule, "ADAPTY_UI_DISMISS_ONBOARDING_VIEW_REQUEST")
            );
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        private static AdaptyUIOnboardingView View() =>
            AdaptyJson.Deserialize<AdaptyUIOnboardingView>(
                BridgeSamples.Get(UiModule, "ADAPTY_UI_CREATE_ONBOARDING_VIEW_RESPONSE")["success"].ToString()
            );
    }
}

#endif
