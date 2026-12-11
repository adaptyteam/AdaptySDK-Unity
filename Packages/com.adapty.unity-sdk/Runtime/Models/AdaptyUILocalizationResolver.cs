using System.Runtime.Serialization;
using UnityEngine.Scripting;

namespace AdaptySDK
{
    /// <summary>
    /// A built-in way of choosing a flow localization from
    /// the preferred locales of <see cref="AdaptyUI.CreateFlowView(AdaptySDK.AdaptyFlow, System.Collections.Generic.IReadOnlyList{string}, AdaptySDK.AdaptyUICreateFlowViewParameters, System.Action{AdaptySDK.AdaptyUIFlowView, AdaptySDK.AdaptyError})"/>.
    /// </summary>
    [Preserve]
    public enum AdaptyUILocalizationResolver
    {
        /// <summary>
        /// <see cref="Legacy"/> for flows made in the legacy Paywall Builder, <see cref="System"/>
        /// for all other flows.
        /// </summary>
        [EnumMember(Value = "auto")]
        Auto = 0,

        /// <summary>
        /// The preferred locales are tried in order, and each one takes the closest localization
        /// the flow has: case and <c>_</c> or <c>-</c> do not matter, and region, script and
        /// language synonyms are taken into account (<c>pt-BR</c> takes <c>pt</c>, <c>zh-TW</c>
        /// takes <c>zh-Hant</c>). Without a match, the flow's default localization is used.
        /// </summary>
        [EnumMember(Value = "system")]
        System = 1,

        /// <summary>
        /// The algorithm of Adapty SDKs before 4.0: only the first preferred locale is used, and
        /// subtags are removed from the right until it equals a localization of the flow. Without
        /// a match, the flow's default localization is used.
        /// </summary>
        [EnumMember(Value = "legacy")]
        Legacy = 2,
    }
}
