namespace AdaptySDK
{
    public sealed partial class AdaptyUICreateFlowViewParameters
    {
        /// <summary>
        /// The first of <see cref="PreferredLocales"/>, or null when there are none. Setting it
        /// replaces <see cref="PreferredLocales"/> with this one identifier; null or blank empties them.
        /// </summary>
        [System.Obsolete("Use PreferredLocales: a flow localization is now chosen from a list of preferred locales, and [] builds the view in the flow's default localization.", true)]
        public string Locale
        {
            get => _PreferredLocales.Count > 0 ? _PreferredLocales[0] : null;
            set => SetLocale(value);
        }

        /// <summary>
        /// Sets <see cref="PreferredLocales"/> to this one identifier, or empties them for null or blank.
        /// </summary>
        /// <param name="locale">The localization to render the flow with, such as "en" or "es".</param>
        [System.Obsolete("Use SetPreferredLocales: a flow localization is now chosen from a list of preferred locales, and none builds the view in the flow's default localization.", true)]
        public AdaptyUICreateFlowViewParameters SetLocale(string locale) =>
            SetPreferredLocales(
                string.IsNullOrWhiteSpace(locale) ? new string[0] : new[] { locale }
            );
    }
}
