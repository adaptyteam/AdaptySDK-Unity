// Helpers for the *BridgeContractTests fixtures, under the same bridge constraint.
#if !UNITY_IOS && !UNITY_ANDROID

using System;
using System.Linq;
using System.Globalization;
using AdaptySDK.Serialization;
using AdaptySDK.TestSupport;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace AdaptySDK.NextTests
{
    /// <summary>
    /// Model-against-sample comparisons shared by the bridge contract fixtures. Every expected
    /// value is read from the RN sample, never written as a literal, so a refresh of the fixtures
    /// needs no edit here.
    /// </summary>
    internal static class BridgeExpect
    {
        /// <summary>
        /// A sample date as the instant it names. Unity hands dates back in local time.
        /// </summary>
        public static DateTime Instant(JToken value) =>
            DateTime.Parse(
                (string)value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal
            );

        public static DateTime? OptionalInstant(JToken value) =>
            value == null || value.Type == JTokenType.Null ? (DateTime?)null : Instant(value);

        public static DateTime? Utc(DateTime? value) => value?.ToUniversalTime();

        public static void Profile(AdaptyProfile profile, JToken sample)
        {
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.ProfileId, Is.EqualTo((string)sample["profile_id"]));
            Assert.That(profile.CustomerUserId, Is.EqualTo((string)sample["customer_user_id"]));
            Assert.That(profile.SegmentId, Is.EqualTo((string)sample["segment_hash"]));
            Assert.That(profile.IsTestUser, Is.EqualTo((bool)sample["is_test_user"]));
            Assert.That(profile.Version, Is.EqualTo((long)sample["timestamp"]));

            var sources = (JArray)sample["applied_attribution_sources"] ?? new JArray();
            Assert.That(
                profile.AppliedExternalAttributionProviders.Select(p => p.RawValue),
                Is.EqualTo(sources.Select(v => (string)v))
            );

            var attributes = (JObject)sample["custom_attributes"] ?? new JObject();
            Assert.That(profile.CustomAttributes.Keys, Is.EquivalentTo(attributes.Properties().Select(p => p.Name)));
            foreach (var attribute in attributes.Properties())
            {
                // Custom attributes come back as the CLR graph of doubles (see AGENTS.md).
                var expected = attribute.Value.Type == JTokenType.String
                    ? (object)(string)attribute.Value
                    : (double)attribute.Value;
                Assert.That(profile.CustomAttributes[attribute.Name], Is.EqualTo(expected), attribute.Name);
            }

            var subscriptions = (JObject)sample["subscriptions"] ?? new JObject();
            Assert.That(profile.Subscriptions.Keys, Is.EquivalentTo(subscriptions.Properties().Select(p => p.Name)));
            foreach (var subscription in subscriptions.Properties())
            {
                Subscription(profile.Subscriptions[subscription.Name], subscription.Value);
            }

            var levels = (JObject)sample["paid_access_levels"] ?? new JObject();
            Assert.That(profile.AccessLevels.Keys, Is.EquivalentTo(levels.Properties().Select(p => p.Name)));
            foreach (var level in levels.Properties())
            {
                AccessLevel(profile.AccessLevels[level.Name], level.Value);
            }
        }

        public static void AccessLevel(AdaptyProfile.AccessLevel level, JToken sample)
        {
            Assert.That(level.Id, Is.EqualTo((string)sample["id"]));
            Assert.That(level.IsActive, Is.EqualTo((bool)sample["is_active"]));
            Assert.That(level.VendorProductId, Is.EqualTo((string)sample["vendor_product_id"]));
            Assert.That(level.Store, Is.EqualTo((string)sample["store"]));
            Assert.That(level.ActivatedAt.ToUniversalTime(), Is.EqualTo(Instant(sample["activated_at"])));
            Assert.That(Utc(level.RenewedAt), Is.EqualTo(OptionalInstant(sample["renewed_at"])));
            Assert.That(Utc(level.ExpiresAt), Is.EqualTo(OptionalInstant(sample["expires_at"])));
            Assert.That(Utc(level.StartsAt), Is.EqualTo(OptionalInstant(sample["starts_at"])));
            Assert.That(level.IsLifetime, Is.EqualTo((bool)sample["is_lifetime"]));
            Assert.That(level.WillRenew, Is.EqualTo((bool)sample["will_renew"]));
            Assert.That(level.IsInGracePeriod, Is.EqualTo((bool)sample["is_in_grace_period"]));
            Assert.That(level.IsRefund, Is.EqualTo((bool)sample["is_refund"]));
            Assert.That(level.OfferId, Is.EqualTo((string)sample["offer_id"]));
            Assert.That(
                level.ActiveIntroductoryOfferType,
                Is.EqualTo((string)sample["active_introductory_offer_type"])
            );
        }

        public static void Subscription(AdaptyProfile.Subscription subscription, JToken sample)
        {
            Assert.That(subscription.Store, Is.EqualTo((string)sample["store"]));
            Assert.That(subscription.VendorProductId, Is.EqualTo((string)sample["vendor_product_id"]));
            Assert.That(subscription.VendorTransactionId, Is.EqualTo((string)sample["vendor_transaction_id"]));
            Assert.That(
                subscription.VendorOriginalTransactionId,
                Is.EqualTo((string)sample["vendor_original_transaction_id"])
            );
            Assert.That(subscription.IsActive, Is.EqualTo((bool)sample["is_active"]));
            Assert.That(subscription.IsLifetime, Is.EqualTo((bool)sample["is_lifetime"]));
            Assert.That(subscription.ActivatedAt.ToUniversalTime(), Is.EqualTo(Instant(sample["activated_at"])));
            Assert.That(Utc(subscription.RenewedAt), Is.EqualTo(OptionalInstant(sample["renewed_at"])));
            Assert.That(Utc(subscription.ExpiresAt), Is.EqualTo(OptionalInstant(sample["expires_at"])));
            Assert.That(subscription.IsInGracePeriod, Is.EqualTo((bool)sample["is_in_grace_period"]));
            Assert.That(subscription.IsSandbox, Is.EqualTo((bool)sample["is_sandbox"]));
            Assert.That(subscription.IsRefund, Is.EqualTo((bool)sample["is_refund"]));
            Assert.That(subscription.WillRenew, Is.EqualTo((bool)sample["will_renew"]));
            Assert.That(
                subscription.ActiveIntroductoryOfferType,
                Is.EqualTo((string)sample["active_introductory_offer_type"])
            );
            Assert.That(subscription.OfferId, Is.EqualTo((string)sample["offer_id"]));
        }

        public static void Error(AdaptyError error, JToken sample) =>
            BridgeContractTests.AssertMatchesSampleError(error, sample);

        /// <summary>
        /// A model the app would hold, built from one of the SDK's own full response fixtures
        /// with the sample's values laid over it: RN's request samples carry only the request's
        /// keys, while Unity builds the request from the whole model the app got back earlier.
        /// </summary>
        public static T Model<T>(
            string responseFixture,
            JToken sampleValues,
            int index = 0,
            params string[] drop
        )
        {
            var model = JToken.Parse(Snapshots.LoadResponse(responseFixture));
            if (model is JArray list)
            {
                model = list[index];
            }

            // Keys of the fixture the sample has no counterpart for, by JSON path.
            foreach (var path in drop)
            {
                model.SelectToken(path)?.Parent?.Remove();
            }

            ((JObject)model).Merge(
                sampleValues,
                new JsonMergeSettings { MergeArrayHandling = MergeArrayHandling.Replace }
            );
            return AdaptyJson.Deserialize<T>(model.ToString());
        }
    }
}

#endif
