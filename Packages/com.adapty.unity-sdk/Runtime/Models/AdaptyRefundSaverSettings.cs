using System;
using System.Runtime.Serialization;
using UnityEngine.Scripting;

namespace AdaptySDK
{
    /// <summary>
    /// iOS only. The current user's Refund Saver settings as stored on the Adapty server.
    /// </summary>
    /// <remarks>
    /// Returned by <see cref="Adapty.GetServerRefundSaverSettings(Action{AdaptyRefundSaverSettings, AdaptyError})"/>.
    /// An update sent from the app is stored on the server at least 15 minutes after it is sent.
    /// </remarks>
    [DataContract]
    [Preserve]
    public sealed class AdaptyRefundSaverSettings
    {
        private AdaptyRefundSaverSettings() { }

        /// <summary>
        /// True if the user gave the consent, false if they denied it, null if it was never set.
        /// When null, Adapty uses <see cref="AppDefaultCollectingRefundDataConsent"/>.
        /// </summary>
        [DataMember(Name = "collecting_refund_data_consent")]
        public readonly bool? CollectingRefundDataConsent;

        /// <summary>
        /// The consent value set for the app in the Adapty Dashboard. Adapty uses it for users whose
        /// <see cref="CollectingRefundDataConsent"/> is null.
        /// </summary>
        [DataMember(Name = "collecting_refund_data_default", IsRequired = true)]
        public readonly bool AppDefaultCollectingRefundDataConsent;

        [DataMember(Name = "refund_preference", IsRequired = true)]
        private readonly string _RefundPreference;

        /// <summary>
        /// The refund preference set for the user; <see cref="AdaptyRefundPreference.NoPreference"/>
        /// if it was never set. A stored <see cref="AdaptyRefundPreference.GrantProrated"/> is returned
        /// as <see cref="AdaptyRefundPreference.Grant"/>. A value this SDK version does not know arrives with its own
        /// <see cref="AdaptyRefundPreference.RawValue"/>.
        /// </summary>
        public AdaptyRefundPreference RefundPreference => new AdaptyRefundPreference(_RefundPreference);

        /// <summary>
        /// A description for logs and the debugger. The format is not part of the contract —
        /// read the members rather than parsing it.
        /// </summary>
        public override string ToString() =>
            $"{nameof(CollectingRefundDataConsent)}: {CollectingRefundDataConsent?.ToString() ?? "null"}, "
            + $"{nameof(AppDefaultCollectingRefundDataConsent)}: {AppDefaultCollectingRefundDataConsent}, "
            + $"{nameof(RefundPreference)}: {_RefundPreference}";
    }
}
