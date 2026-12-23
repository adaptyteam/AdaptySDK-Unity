using System;
using UnityEngine.Scripting;

namespace AdaptySDK
{
    /// <summary>
    /// iOS only. What to tell the App Store when it consults you about a refund request for this user.
    /// </summary>
    /// <remarks>
    /// A preference, not a decision — the App Store is not obliged to follow it. The shared
    /// instances are the values known when this SDK version was released, not the limit: the
    /// Adapty server may return a value added later, which arrives with its own
    /// <see cref="RawValue"/>, and one can be sent with
    /// <see cref="AdaptyRefundPreference(string)"/>.
    /// </remarks>
    [Preserve]
    public sealed class AdaptyRefundPreference : IEquatable<AdaptyRefundPreference>
    {
        /// <summary>
        /// The identifier the Adapty server knows the preference by.
        /// </summary>
        public readonly string RawValue;

        /// <summary>
        /// Creates a preference from its identifier — for a value added after the shared instances
        /// were snapshotted.
        /// </summary>
        /// <param name="rawValue">The identifier the Adapty server knows the preference by.</param>
        /// <exception cref="ArgumentNullException">The identifier is null.</exception>
        public AdaptyRefundPreference(string rawValue)
        {
            RawValue = rawValue ?? throw new ArgumentNullException(nameof(rawValue));
        }

        /// <summary>
        /// Express no preference and let the App Store decide.
        /// </summary>
        public static readonly AdaptyRefundPreference NoPreference = new("no_preference");

        /// <summary>
        /// Ask the App Store to grant the refund.
        /// </summary>
        public static readonly AdaptyRefundPreference Grant = new("grant");

        /// <summary>
        /// Ask the App Store to decline it.
        /// </summary>
        public static readonly AdaptyRefundPreference Decline = new("decline");

        /// <summary>
        /// Ask the App Store to grant a prorated refund.
        /// </summary>
        /// <remarks>
        /// The server stores it but returns it as <see cref="Grant"/> from
        /// <see cref="Adapty.GetServerRefundSaverSettings(Action{AdaptyRefundSaverSettings, AdaptyError})"/>.
        /// </remarks>
        public static readonly AdaptyRefundPreference GrantProrated = new("grant_prorated");

        /// <summary>
        /// Whether the other preference carries the same identifier.
        /// </summary>
        /// <param name="other">The preference to compare with.</param>
        public bool Equals(AdaptyRefundPreference other) =>
            other is not null && RawValue == other.RawValue;

        /// <summary>
        /// Whether the other object is a preference carrying the same identifier.
        /// </summary>
        /// <param name="obj">The object to compare with.</param>
        public override bool Equals(object obj) => Equals(obj as AdaptyRefundPreference);

        /// <summary>
        /// The hash code of the identifier.
        /// </summary>
        public override int GetHashCode() => RawValue.GetHashCode();

        /// <summary>
        /// Whether both preferences carry the same identifier, or both are null.
        /// </summary>
        /// <param name="a">The left preference.</param>
        /// <param name="b">The right preference.</param>
        public static bool operator ==(AdaptyRefundPreference a, AdaptyRefundPreference b) =>
            a is null ? b is null : a.Equals(b);

        /// <summary>
        /// Whether the preferences carry different identifiers, or exactly one is null.
        /// </summary>
        /// <param name="a">The left preference.</param>
        /// <param name="b">The right preference.</param>
        public static bool operator !=(AdaptyRefundPreference a, AdaptyRefundPreference b) =>
            !(a == b);

        /// <summary>
        /// The identifier itself.
        /// </summary>
        public override string ToString() => RawValue;
    }
}
