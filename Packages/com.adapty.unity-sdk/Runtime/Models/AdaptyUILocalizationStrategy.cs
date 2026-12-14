using System;
using System.Runtime.Serialization;
using UnityEngine.Scripting;

namespace AdaptySDK
{
    /// <summary>
    /// How a flow localization is chosen from
    /// the preferred locales of <see cref="AdaptyUI.CreateFlowView(AdaptySDK.AdaptyFlow, System.Collections.Generic.IReadOnlyList{string}, AdaptySDK.AdaptyUICreateFlowViewParameters, System.Action{AdaptySDK.AdaptyUIFlowView, AdaptySDK.AdaptyError})"/>: a built-in
    /// <see cref="AdaptyUILocalizationResolver"/>, or a custom resolver asked first.
    /// </summary>
    /// <example>
    /// <code>
    /// AdaptyUILocalizationStrategy.System
    /// AdaptyUILocalizationStrategy.Custom(
    ///     (preferred, source) => preferred.FirstOrDefault(l => source.Locales.Contains(l)),
    ///     AdaptyUILocalizationResolver.Legacy)
    /// </code>
    /// </example>
    [DataContract]
    [Preserve]
    public sealed class AdaptyUILocalizationStrategy
    {
        /// <summary>
        /// <see cref="AdaptyUILocalizationResolver.Auto"/>, the default.
        /// </summary>
        public static readonly AdaptyUILocalizationStrategy Auto = new AdaptyUILocalizationStrategy(
            AdaptyUILocalizationResolver.Auto,
            null
        );

        /// <summary>
        /// <see cref="AdaptyUILocalizationResolver.System"/>.
        /// </summary>
        public static readonly AdaptyUILocalizationStrategy System = new AdaptyUILocalizationStrategy(
            AdaptyUILocalizationResolver.System,
            null
        );

        /// <summary>
        /// <see cref="AdaptyUILocalizationResolver.Legacy"/>.
        /// </summary>
        public static readonly AdaptyUILocalizationStrategy Legacy = new AdaptyUILocalizationStrategy(
            AdaptyUILocalizationResolver.Legacy,
            null
        );

        /// <summary>
        /// The built-in resolver: the whole strategy without <see cref="CustomResolver"/>, the
        /// fallback with it.
        /// </summary>
        [DataMember(Name = "resolver", IsRequired = true)]
        public readonly AdaptyUILocalizationResolver Resolver;

        /// <summary>
        /// Asked first, before <see cref="Resolver"/>. Null for a built-in strategy.
        /// </summary>
        public readonly AdaptyUICustomLocalizationResolver CustomResolver;

        private AdaptyUILocalizationStrategy(
            AdaptyUILocalizationResolver resolver,
            AdaptyUICustomLocalizationResolver customResolver
        )
        {
            Resolver = resolver;
            CustomResolver = customResolver;
        }

        /// <summary>
        /// A custom resolver, with <see cref="AdaptyUILocalizationResolver.Auto"/> choosing when it
        /// gives no valid answer.
        /// </summary>
        /// <param name="customResolver">Asked first; see <see cref="AdaptyUICustomLocalizationResolver"/>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="customResolver"/> is null.</exception>
        public static AdaptyUILocalizationStrategy Custom(
            AdaptyUICustomLocalizationResolver customResolver
        ) => Custom(customResolver, AdaptyUILocalizationResolver.Auto);

        /// <summary>
        /// A custom resolver, with <paramref name="fallbackResolver"/> choosing when it gives no
        /// valid answer.
        /// </summary>
        /// <param name="customResolver">Asked first; see <see cref="AdaptyUICustomLocalizationResolver"/>.</param>
        /// <param name="fallbackResolver">The built-in resolver used when the custom one gives no valid answer.</param>
        /// <exception cref="ArgumentNullException"><paramref name="customResolver"/> is null.</exception>
        public static AdaptyUILocalizationStrategy Custom(
            AdaptyUICustomLocalizationResolver customResolver,
            AdaptyUILocalizationResolver fallbackResolver
        )
        {
            if (customResolver is null)
            {
                throw new ArgumentNullException(nameof(customResolver));
            }

            return new AdaptyUILocalizationStrategy(fallbackResolver, customResolver);
        }

        /// <summary>
        /// A description for logs and the debugger. The format is not part of the contract —
        /// read the members rather than parsing it.
        /// </summary>
        public override string ToString() =>
            $"{nameof(Resolver)}: {Resolver}, "
            + $"{nameof(CustomResolver)}: {(CustomResolver is null ? "null" : "set")}";
    }
}
