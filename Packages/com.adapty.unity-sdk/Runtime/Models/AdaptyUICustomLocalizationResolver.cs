using System.Collections.Generic;

namespace AdaptySDK
{
    /// <summary>
    /// Chooses a flow localization when the built-in resolvers do not fit. Set it with
    /// <see cref="AdaptyUILocalizationStrategy.Custom(AdaptyUICustomLocalizationResolver)"/>.
    /// </summary>
    /// <remarks>
    /// Return one of <see cref="AdaptyUILocalizationSource.Locales"/> or
    /// <see cref="AdaptyUILocalizationSource.DefaultLocale"/>, spelled exactly the same, case
    /// included, or null to leave the choice to the fallback resolver. Any other identifier falls
    /// back too, and so does an exception, which the SDK then logs.
    /// <para>
    /// It is called on the main thread while the flow view is being built, and the native SDK waits
    /// for the answer for about 2 seconds; a later answer is ignored. Return at once: no network
    /// requests, no waiting on other work. If the main thread is busy for longer than that - a scene
    /// loading, for example - the fallback resolver chooses, and the resolver is still called once
    /// the main thread is free, but its answer is ignored.
    /// </para>
    /// <para>Not called for a flow with a single localization.</para>
    /// </remarks>
    /// <param name="preferredLocales">
    /// The preferred locales passed to <see cref="AdaptyUI.CreateFlowView(AdaptySDK.AdaptyFlow, System.Collections.Generic.IReadOnlyList{string}, AdaptySDK.AdaptyUICreateFlowViewParameters, System.Action{AdaptySDK.AdaptyUIFlowView, AdaptySDK.AdaptyError})"/>, in order. May be empty.
    /// </param>
    /// <param name="source">The localizations the flow has.</param>
    /// <returns>The identifier of the localization to build the view with, or null.</returns>
    public delegate string AdaptyUICustomLocalizationResolver(
        IReadOnlyList<string> preferredLocales,
        AdaptyUILocalizationSource source
    );
}
