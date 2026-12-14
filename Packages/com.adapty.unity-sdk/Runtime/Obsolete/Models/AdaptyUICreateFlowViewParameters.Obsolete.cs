namespace AdaptySDK
{
    public sealed partial class AdaptyUICreateFlowViewParameters
    {
        /// <summary>
        /// Retired in 4.6: the preferred locales are an argument of <c>AdaptyUI.CreateFlowView</c>.
        /// Always null.
        /// </summary>
        [System.Obsolete(AdaptyUI.PreferredLocalesRequired, true)]
        public string Locale
        {
            get => null;
            set { }
        }

        /// <summary>
        /// Retired in 4.6: the preferred locales are an argument of <c>AdaptyUI.CreateFlowView</c>.
        /// Changes nothing.
        /// </summary>
        /// <param name="locale">Ignored.</param>
        [System.Obsolete(AdaptyUI.PreferredLocalesRequired, true)]
        public AdaptyUICreateFlowViewParameters SetLocale(string locale) => this;
    }
}
