using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine.Scripting;

namespace AdaptySDK
{
    /// <summary>
    /// The localizations a flow offers, handed to an <see cref="AdaptyUICustomLocalizationResolver"/>.
    /// </summary>
    [Preserve]
    public sealed class AdaptyUILocalizationSource
    {
        internal AdaptyUILocalizationSource(IEnumerable<string> locales, string defaultLocale)
        {
            Locales = new ReadOnlyCollection<string>(new List<string>(locales ?? new string[0]));
            DefaultLocale = defaultLocale;
        }

        /// <summary>
        /// The identifiers of the flow's localizations, spelled as in the flow. Their order is not
        /// meaningful.
        /// </summary>
        public IReadOnlyList<string> Locales { get; }

        /// <summary>
        /// The identifier of the flow's default localization, or null when the flow names none.
        /// </summary>
        public string DefaultLocale { get; }

        /// <summary>
        /// A description for logs and the debugger. The format is not part of the contract —
        /// read the members rather than parsing it.
        /// </summary>
        public override string ToString() =>
            $"{nameof(Locales)}: [{string.Join(", ", Locales)}], "
            + $"{nameof(DefaultLocale)}: {DefaultLocale}";
    }
}
