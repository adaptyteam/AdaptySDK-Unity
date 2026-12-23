using System.Runtime.Serialization;
using UnityEngine.Scripting;

namespace AdaptySDK
{
    /// <summary>
    /// The balance of one virtual currency in a profile.
    /// </summary>
    /// <remarks>
    /// Read it from <see cref="AdaptyProfile.VirtualCurrencies"/>, keyed by the currency identifier
    /// configured in the Adapty Dashboard.
    /// </remarks>
    [DataContract]
    [Preserve]
    public sealed class AdaptyVirtualCurrencyBalance
    {
        private AdaptyVirtualCurrencyBalance() { }

        /// <summary>
        /// The amount of the currency the user can spend. Never negative.
        /// </summary>
        [DataMember(Name = "available", IsRequired = true)]
        public readonly long Available;

        /// <summary>
        /// A description for logs and the debugger. The format is not part of the contract —
        /// read the members rather than parsing it.
        /// </summary>
        public override string ToString() => $"{nameof(Available)}: {Available}";
    }
}
