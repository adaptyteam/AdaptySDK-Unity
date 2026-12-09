// Same bridge constraint as TransportTests: the requests are captured behind the no-op bridge,
// which only the Editor configuration compiles in.
#if !UNITY_IOS && !UNITY_ANDROID

using System;
using System.Linq;
using AdaptySDK.TestSupport;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// Activation, the profile, the user and the SDK's configuration calls against RN's
    /// <c>activation</c>, <c>profile</c>, <c>user-management</c> and <c>configuration</c> samples.
    /// </summary>
    /// <remarks>
    /// Where Unity's API cannot express a sample one to one, the test says so and matches what it
    /// can: <c>activate</c> sends Unity's whole configuration with its defaults, so it is matched
    /// partially; <c>set_integration_identifiers</c> takes one key per call; the Editor's
    /// <c>set_fallback</c> sends no path; and <c>identify</c> takes the iOS app account token as a
    /// <see cref="Guid"/>, which RN's non-UUID sample token cannot be.
    /// </remarks>
    [TestFixture]
    public class AccountBridgeContractTests
    {
        private readonly BridgeRecorder _bridge = new BridgeRecorder();

        [SetUp]
        public void Setup() => _bridge.Install();

        [TearDown]
        public void TearDown() => BridgeRecorder.Uninstall();

        [TestCase("ACTIVATE_REQUEST_MINIMAL")]
        [TestCase("ACTIVATE_REQUEST_WITH_LOG_LEVEL")]
        [TestCase("ACTIVATE_REQUEST_WITH_CUSTOMER_USER_ID")]
        [TestCase("ACTIVATE_REQUEST_FULL")]
        public void ActivateSendsTheConfiguration(string name)
        {
            var sample = BridgeSamples.Get("activation", name);
            var configuration = sample["configuration"];
            var builder = new AdaptyConfiguration.Builder((string)configuration["api_key"]);
            if (configuration["customer_user_id"] != null)
            {
                builder.SetCustomerUserId((string)configuration["customer_user_id"]);
            }
            if (configuration["log_level"] != null)
            {
                builder.LogLevel = AdaptySDK.Serialization.AdaptyJson.Deserialize<AdaptyLogLevel>(
                    configuration["log_level"].ToString(Newtonsoft.Json.Formatting.None)
                );
            }
            if (configuration["observer_mode"] != null)
            {
                builder.SetObserverMode((bool)configuration["observer_mode"]);
            }
            if (configuration["ip_address_collection_disabled"] != null)
            {
                builder.SetIPAddressCollectionDisabled((bool)configuration["ip_address_collection_disabled"]);
            }
            if (configuration["server_cluster"] != null)
            {
                builder.SetServerCluster(
                    AdaptySDK.Serialization.AdaptyJson.Deserialize<AdaptyServerCluster>(
                        configuration["server_cluster"].ToString(Newtonsoft.Json.Formatting.None)
                    )
                );
            }
            _bridge.Reply("activate", BridgeSamples.Json("activation", "ACTIVATE_RESPONSE_SUCCESS"));

            AdaptyError error = null;
            var called = false;
            Adapty.Activate(builder.Build(), e => (called, error) = (true, e));

            // Partial: Unity sends its whole configuration, defaults included, where RN's samples
            // name only what they set.
            _bridge.AssertSent("activate", sample);
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        [Test]
        public void ActivateErrorReplyIsMappedToAnAdaptyError()
        {
            var sample = BridgeSamples.Get("activation", "ACTIVATE_RESPONSE_ERROR");
            _bridge.Reply("activate", sample.ToString());

            AdaptyError error = null;
            Adapty.Activate(new AdaptyConfiguration.Builder("test_api_key_12345").Build(), e => error = e);

            BridgeExpect.Error(error, sample);
        }

        [TestCase("GET_PROFILE_RESPONSE_WITH_CUSTOM_ATTRS")]
        [TestCase("GET_PROFILE_RESPONSE_WITH_PREMIUM")]
        [TestCase("GET_PROFILE_RESPONSE_PLAY_STORE_OFFER")]
        public void GetProfileSendsTheBareRequestAndDecodesTheProfile(string name)
        {
            var reply = BridgeSamples.Get("profile", name);
            _bridge.Reply("get_profile", reply.ToString());

            AdaptyProfile profile = null;
            AdaptyError error = null;
            Adapty.GetProfile((value, e) => (profile, error) = (value, e));

            _bridge.AssertSentExactly("get_profile", BridgeSamples.Get("profile", "GET_PROFILE_REQUEST"));
            Assert.That(error, Is.Null);
            BridgeExpect.Profile(profile, reply["success"]);
        }

        [Test]
        public void UpdateProfileSendsTheCustomAttributes()
        {
            var sample = BridgeSamples.Get("profile", "UPDATE_PROFILE_REQUEST_CUSTOM_ATTRS");
            var builder = new AdaptyProfileParameters.Builder();
            foreach (var attribute in ((JObject)sample["params"]["custom_attributes"]).Properties())
            {
                builder.SetCustomDoubleAttribute(attribute.Name, (double)attribute.Value);
            }
            _bridge.Reply("update_profile", BridgeSamples.Json("profile", "UPDATE_PROFILE_RESPONSE_SUCCESS"));

            AdaptyError error = null;
            var called = false;
            Adapty.UpdateProfile(builder.Build(), e => (called, error) = (true, e));

            _bridge.AssertSentExactly("update_profile", sample);
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        [Test]
        public void UpdateProfileErrorReplyIsMappedToAnAdaptyError()
        {
            var sample = BridgeSamples.Get("profile", "UPDATE_PROFILE_RESPONSE_ERROR");
            _bridge.Reply("update_profile", sample.ToString());

            AdaptyError error = null;
            Adapty.UpdateProfile(new AdaptyProfileParameters.Builder().SetFirstName("a").Build(), e => error = e);

            BridgeExpect.Error(error, sample);
        }

        [Test]
        public void IdentifySendsTheCustomerUserId()
        {
            var sample = BridgeSamples.Get("user-management", "IDENTIFY_REQUEST");
            _bridge.Reply("identify", BridgeSamples.Json("user-management", "IDENTIFY_RESPONSE_SUCCESS"));

            AdaptyError error = null;
            var called = false;
            Adapty.Identify((string)sample["customer_user_id"], e => (called, error) = (true, e));

            _bridge.AssertSentExactly("identify", sample);
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        [Test]
        public void IdentifySendsTheAndroidObfuscatedAccountId()
        {
            var sample = BridgeSamples.Get("user-management", "IDENTIFY_REQUEST_WITH_ANDROID_ACCOUNT");
            _bridge.Reply("identify", BridgeSamples.Json("user-management", "IDENTIFY_RESPONSE_SUCCESS"));

            Adapty.Identify(
                (string)sample["customer_user_id"],
                Guid.Empty,
                (string)sample["parameters"]["obfuscated_account_id"],
                _ => { }
            );

            _bridge.AssertSentExactly("identify", sample);
        }

        [Test]
        public void IdentifySendsTheAppAccountTokenUnderTheSampleKey()
        {
            // RN's token is "ios_token_abc", which the contract (a UUID) and Unity's Guid parameter
            // both reject; BridgeSchemaTests lists that sample. The key and its place still match.
            var sample = BridgeSamples.Get("user-management", "IDENTIFY_REQUEST_WITH_APP_ACCOUNT_TOKEN");
            var token = Guid.Parse("8f14e45f-ceea-467a-9a36-dedd4bea2543");
            sample["parameters"]["app_account_token"] = token.ToString();
            _bridge.Reply("identify", BridgeSamples.Json("user-management", "IDENTIFY_RESPONSE_SUCCESS"));

            Adapty.Identify((string)sample["customer_user_id"], token, null, _ => { });

            _bridge.AssertSentExactly("identify", sample);
        }

        [Test]
        public void LogoutSendsTheBareRequest()
        {
            _bridge.Reply("logout", BridgeSamples.Json("user-management", "LOGOUT_RESPONSE_SUCCESS"));

            AdaptyError error = null;
            var called = false;
            Adapty.Logout(e => (called, error) = (true, e));

            _bridge.AssertSentExactly("logout", BridgeSamples.Get("user-management", "LOGOUT_REQUEST"));
            Assert.That(called, Is.True);
            Assert.That(error, Is.Null);
        }

        [Test]
        public void SetLogLevelSendsTheLevel()
        {
            var sample = BridgeSamples.Get("configuration", "SET_LOG_LEVEL_REQUEST");
            _bridge.Reply("set_log_level", BridgeSamples.Json("configuration", "SET_LOG_LEVEL_RESPONSE"));

            Adapty.SetLogLevel(
                AdaptySDK.Serialization.AdaptyJson.Deserialize<AdaptyLogLevel>(
                    sample["value"].ToString(Newtonsoft.Json.Formatting.None)
                ),
                _ => { }
            );

            _bridge.AssertSentExactly("set_log_level", sample);
        }

        [Test]
        public void SetFallbackInTheEditorSendsNoPath()
        {
            // The path is resolved per platform (StreamingAssets on a device); the Editor has none
            // and sends the bare request, as AGENTS.md describes. RN's samples name a path or an
            // asset id; the device forms are pinned by TransportTests' platform snapshots.
            var sample = BridgeSamples.Get("configuration", "SET_FALLBACK_REQUEST_WITH_PATH");
            Assert.That(sample["path"], Is.Not.Null);
            sample["path"].Parent.Remove();
            _bridge.Reply("set_fallback", BridgeSamples.Json("configuration", "SET_FALLBACK_RESPONSE_SUCCESS"));

            Adapty.SetFallback("fallback.json", _ => { });

            _bridge.AssertSentExactly("set_fallback", sample);
        }

        [Test]
        public void SetIntegrationIdentifierSendsOneKeyPerCall()
        {
            // Unity's API takes one key and value per call; RN's sample sets two in one request.
            // Each Unity request must be the sample's request narrowed to its own key.
            var sample = BridgeSamples.Get("configuration", "SET_INTEGRATION_IDENTIFIER_REQUEST");
            var keyValues = ((JObject)sample["key_values"]).Properties().ToList();
            Assert.That(keyValues, Has.Count.GreaterThan(1));
            _bridge.Reply(
                "set_integration_identifiers",
                BridgeSamples.Json("configuration", "SET_INTEGRATION_IDENTIFIER_RESPONSE_SUCCESS")
            );

            foreach (var pair in keyValues)
            {
                Adapty.SetIntegrationIdentifier(pair.Name, (string)pair.Value, _ => { });

                var narrowed = sample.DeepClone();
                narrowed["key_values"] = new JObject { [pair.Name] = pair.Value.DeepClone() };
                _bridge.AssertSentExactly("set_integration_identifiers", narrowed);
            }
        }

        [Test]
        public void UpdateExternalAttributionSendsTheJsonAndProvider()
        {
            var sample = BridgeSamples.Get("configuration", "UPDATE_EXTERNAL_ATTRIBUTION_DATA_REQUEST");
            Assert.That((string)sample["provider"], Is.EqualTo(AdaptyExternalAttributionProvider.Appsflyer.RawValue));
            _bridge.Reply(
                "update_external_attribution_data",
                BridgeSamples.Json("configuration", "UPDATE_EXTERNAL_ATTRIBUTION_DATA_RESPONSE_SUCCESS")
            );

            Adapty.UpdateExternalAttribution(
                (string)sample["attribution"],
                AdaptyExternalAttributionProvider.Appsflyer,
                _ => { }
            );

            _bridge.AssertSentExactly("update_external_attribution_data", sample);
        }
    }
}

#endif
