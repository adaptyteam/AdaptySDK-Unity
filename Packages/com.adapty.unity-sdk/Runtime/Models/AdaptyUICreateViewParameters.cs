using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.Serialization;
using UnityEngine.Scripting;

namespace AdaptySDK
{
    /// <summary>
    /// The optional extras of <see cref="AdaptyUI.CreateFlowView(AdaptySDK.AdaptyFlow, System.Collections.Generic.IReadOnlyList{string}, AdaptySDK.AdaptyUICreateFlowViewParameters, System.Action{AdaptySDK.AdaptyUIFlowView, AdaptySDK.AdaptyError})"/>: how the
    /// localization is chosen from the preferred locales passed there, which layout to render,
    /// how long to wait, the tags, timers and assets the flow substitutes into its layout, and the
    /// payload its script starts with.
    /// </summary>
    /// <remarks>
    /// A dictionary handed to a setter is copied, so writing into your own copy afterwards does
    /// not change what the view is built with.
    /// </remarks>
    [DataContract]
    [Preserve]
    public sealed partial class AdaptyUICreateFlowViewParameters
    {
        [DataMember(Name = "localization_strategy", IsRequired = true)]
        private AdaptyUILocalizationStrategy _LocalizationStrategy = AdaptyUILocalizationStrategy.Auto;

        /// <summary>
        /// How the flow localization is chosen from the preferred locales passed to
        /// <see cref="AdaptyUI.CreateFlowView(AdaptySDK.AdaptyFlow, System.Collections.Generic.IReadOnlyList{string}, AdaptySDK.AdaptyUICreateFlowViewParameters, System.Action{AdaptySDK.AdaptyUIFlowView, AdaptySDK.AdaptyError})"/>.
        /// <see cref="AdaptyUILocalizationStrategy.Auto"/> by default.
        /// </summary>
        [Preserve]
        public AdaptyUILocalizationStrategy LocalizationStrategy => _LocalizationStrategy;

        /// <summary>
        /// The identifier of the layout to render, instead of the one the flow resolves for the
        /// current device. When null, the flow picks the layout itself.
        /// </summary>
        /// <remarks>
        /// The id is the one the layout carries in the flow's schema, so a value naming no layout
        /// there fails view creation rather than falling back to the resolved one.
        /// </remarks>
        [DataMember(Name = "custom_layout_id")]
        public string CustomLayoutId;

        /// <summary>
        /// How long to wait for the flow's assets before giving up. Null leaves the native
        /// default.
        /// </summary>
        public TimeSpan? LoadTimeout;

        /// <summary>
        /// The contract carries the timeout in seconds, not as a duration literal.
        /// </summary>
        [DataMember(Name = "load_timeout")]
        [Preserve]
        private double? LoadTimeoutInSeconds => LoadTimeout?.TotalSeconds;

        /// <summary>
        /// Fetches the flow's products while the view is being built, so the first frame already
        /// has prices. Null leaves the native default.
        /// </summary>
        [DataMember(Name = "preload_products")]
        public bool? PreloadProducts;

        [DataMember(Name = "custom_tags")]
        private Dictionary<string, string> _CustomTags;

        /// <summary>
        /// The values the flow substitutes for its custom tags, keyed by tag name. Null when none were set.
        /// </summary>
        [Preserve]
        public IReadOnlyDictionary<string, string> CustomTags =>
            _CustomTags is null ? null : new ReadOnlyDictionary<string, string>(_CustomTags);

        [DataMember(Name = "custom_timers")]
        private Dictionary<string, DateTime> _CustomTimers;

        /// <summary>
        /// When each of the flow's custom timers ends, keyed by timer name. A value with no <see cref="DateTimeKind"/> of its own is read as the user's local clock. Null when none were set.
        /// </summary>
        [Preserve]
        public IReadOnlyDictionary<string, DateTime> CustomTimers =>
            _CustomTimers is null ? null : new ReadOnlyDictionary<string, DateTime>(_CustomTimers);

        [DataMember(Name = "custom_assets")]
        private Dictionary<string, AdaptyCustomAsset> _CustomAssets;

        /// <summary>
        /// The assets the flow uses in place of its own, keyed by the asset id in the layout. Null when none were set.
        /// </summary>
        [Preserve]
        public IReadOnlyDictionary<string, AdaptyCustomAsset> CustomAssets =>
            _CustomAssets is null ? null : new ReadOnlyDictionary<string, AdaptyCustomAsset>(_CustomAssets);

        /// <summary>
        /// Android only. Purchase parameters applied to the products the flow offers. Ignored on iOS.
        /// </summary>
        private Dictionary<
            AdaptyProductIdentifier,
            AdaptyPurchaseParameters
        > _ProductPurchaseParameters;

        /// <summary>
        /// Android only. The purchase extras to apply to each product the flow offers, keyed by
        /// identifier. Null when none were set; ignored on iOS.
        /// </summary>
        [Preserve]
        public IReadOnlyDictionary<
            AdaptyProductIdentifier,
            AdaptyPurchaseParameters
        > ProductPurchaseParameters =>
            _ProductPurchaseParameters is null
                ? null
                : new ReadOnlyDictionary<AdaptyProductIdentifier, AdaptyPurchaseParameters>(
                    _ProductPurchaseParameters
                );

        /// <summary>
        /// The contract keys these by <c>adapty_product_id</c> — neither the composite identifier
        /// the app passes nor the store's own <c>vendor_product_id</c>. Swapping in either of those
        /// compiles and sends a well-formed request whose parameters match no product.
        /// </summary>
        [DataMember(Name = "product_purchase_parameters")]
        [Preserve]
        private Dictionary<string, AdaptyPurchaseParameters> ProductPurchaseParametersForRequest
        {
            get
            {
                if (_ProductPurchaseParameters is null)
                {
                    return null;
                }

                var result = new Dictionary<string, AdaptyPurchaseParameters>();
                foreach (var entry in _ProductPurchaseParameters)
                {
                    result[entry.Key._AdaptyProductId] = entry.Value;
                }
                return result;
            }
        }

        /// <summary>
        /// Android only. Lays the view out without safe area paddings when false. Null leaves the
        /// native default, which is true. Ignored on iOS.
        /// </summary>
        [DataMember(Name = "enable_safe_area_paddings")]
        public bool? EnableSafeAreaPaddings;

        // Not a [DataMember]: the payload is the app's own graph, so AdaptyUI.CreateFlowView adds
        // it to the request where the transport encodes it, inside its guard.
        private Dictionary<string, object> _StartPayload;

        /// <summary>
        /// The object the flow's script receives as <c>SDKEnv.startPayload</c> when it starts. Null
        /// when none was set.
        /// </summary>
        public IReadOnlyDictionary<string, object> StartPayload =>
            _StartPayload is null ? null : new ReadOnlyDictionary<string, object>(_StartPayload);

        /// <summary>
        /// A description for logs and the debugger. The format is not part of the contract —
        /// read the members rather than parsing it.
        /// </summary>
        public override string ToString()
        {
            string Render<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> dictionary) =>
                dictionary == null
                    ? "null"
                    : "{" + string.Join(", ", dictionary.Select(kv => $"{kv.Key}: {kv.Value}")) + "}";

            return $"{nameof(LocalizationStrategy)}: {{{LocalizationStrategy}}}, "
                + $"{nameof(CustomLayoutId)}: {CustomLayoutId}, "
                + $"{nameof(LoadTimeout)}: {LoadTimeout}, "
                + $"{nameof(PreloadProducts)}: {PreloadProducts}, "
                + $"{nameof(CustomTags)}: {Render(CustomTags)}, "
                + $"{nameof(CustomTimers)}: {Render(CustomTimers)}, "
                + $"{nameof(CustomAssets)}: {Render(CustomAssets)}, "
                + $"{nameof(ProductPurchaseParameters)}: {Render(ProductPurchaseParameters)}, "
                + $"{nameof(EnableSafeAreaPaddings)}: {EnableSafeAreaPaddings}, "
                + $"{nameof(StartPayload)}: {Render(StartPayload)}";
        }

        /// <summary>
        /// Sets <see cref="LocalizationStrategy"/>.
        /// </summary>
        /// <param name="localizationStrategy">How the localization is chosen. Null means <see cref="AdaptyUILocalizationStrategy.Auto"/>.</param>
        public AdaptyUICreateFlowViewParameters SetLocalizationStrategy(
            AdaptyUILocalizationStrategy localizationStrategy
        )
        {
            _LocalizationStrategy = localizationStrategy ?? AdaptyUILocalizationStrategy.Auto;
            return this;
        }

        /// <summary>
        /// Sets <see cref="CustomLayoutId"/>.
        /// </summary>
        /// <param name="customLayoutId">The id of the layout to render, as the flow's schema names it.</param>
        public AdaptyUICreateFlowViewParameters SetCustomLayoutId(string customLayoutId)
        {
            CustomLayoutId = customLayoutId;
            return this;
        }

        /// <summary>
        /// Sets <see cref="LoadTimeout"/>.
        /// </summary>
        /// <param name="loadTimeout">How long to wait for the flow's assets.</param>
        public AdaptyUICreateFlowViewParameters SetLoadTimeout(TimeSpan? loadTimeout)
        {
            LoadTimeout = loadTimeout;
            return this;
        }

        /// <summary>
        /// Sets <see cref="PreloadProducts"/>.
        /// </summary>
        /// <param name="preloadProducts">True to fetch the products while the view is built.</param>
        public AdaptyUICreateFlowViewParameters SetPreloadProducts(bool? preloadProducts)
        {
            PreloadProducts = preloadProducts;
            return this;
        }

        /// <summary>
        /// Sets <see cref="CustomTags"/>, copying the dictionary.
        /// </summary>
        /// <remarks>
        /// Tags starting with <c>VC_</c> show the user's virtual currency balances: a value passed
        /// for one is ignored.
        /// </remarks>
        /// <param name="customTags">The value for each custom tag, keyed by tag name.</param>
        public AdaptyUICreateFlowViewParameters SetCustomTags(
            IReadOnlyDictionary<string, string> customTags
        )
        {
            _CustomTags = Copy(customTags);
            return this;
        }

        // Copied, so a caller that keeps writing to its own dictionary after handing it over does
        // not change what the view will be built with.
        private static Dictionary<TKey, TValue> Copy<TKey, TValue>(
            IReadOnlyDictionary<TKey, TValue> source
        )
        {
            if (source is null)
            {
                return null;
            }

            var copy = new Dictionary<TKey, TValue>();
            foreach (var entry in source)
            {
                copy[entry.Key] = entry.Value;
            }
            return copy;
        }

        /// <param name="customTimers">
        /// When each timer ends. A <see cref="DateTime"/> with no <see cref="DateTimeKind"/> of its
        /// own is read as the user's local clock, so
        /// <c>new DateTime(2026, 7, 30, 22, 0, 0)</c> means 22:00 where the user is; pass a
        /// <see cref="DateTimeKind.Utc"/> value to mean 22:00 UTC.
        /// </param>
        /// <summary>
        /// Sets <see cref="CustomTimers"/>, copying the dictionary.
        /// </summary>
        public AdaptyUICreateFlowViewParameters SetCustomTimers(
            IReadOnlyDictionary<string, DateTime> customTimers
        )
        {
            _CustomTimers = Copy(customTimers);
            return this;
        }

        /// <summary>
        /// Sets <see cref="CustomAssets"/>, copying the dictionary.
        /// </summary>
        /// <param name="customAssets">The asset to use for each id in the layout.</param>
        public AdaptyUICreateFlowViewParameters SetCustomAssets(
            IReadOnlyDictionary<string, AdaptyCustomAsset> customAssets
        )
        {
            _CustomAssets = Copy(customAssets);
            return this;
        }

        /// <summary>
        /// Sets <see cref="ProductPurchaseParameters"/>, copying the dictionary. Android only.
        /// </summary>
        /// <param name="productPurchaseParameters">The purchase extras for each product.</param>
        /// <exception cref="ArgumentException">Two identifiers share one <c>adapty_product_id</c>.</exception>
        public AdaptyUICreateFlowViewParameters SetProductPurchaseParameters(
            IReadOnlyDictionary<AdaptyProductIdentifier, AdaptyPurchaseParameters> productPurchaseParameters
        )
        {
            if (productPurchaseParameters != null)
            {
                var seen = new HashSet<string>();
                foreach (var entry in productPurchaseParameters)
                {
                    if (!seen.Add(entry.Key._AdaptyProductId))
                    {
                        throw new ArgumentException(
                            $"Two product identifiers share adapty_product_id \"{entry.Key._AdaptyProductId}\".",
                            nameof(productPurchaseParameters)
                        );
                    }
                }
            }

            _ProductPurchaseParameters = Copy(productPurchaseParameters);
            return this;
        }

        /// <summary>
        /// Sets <see cref="StartPayload"/>, copying the top level of the dictionary.
        /// </summary>
        /// <remarks>
        /// Nested dictionaries and lists are not copied: they are read when the view is created, so
        /// keep them unchanged until the create call completes.
        /// </remarks>
        /// <param name="startPayload">The payload: strings, booleans, numbers, nulls, lists and nested dictionaries with string keys. A graph that cannot be written as JSON, such as one that contains itself, fails <see cref="AdaptyUI.CreateFlowView(AdaptySDK.AdaptyFlow, System.Collections.Generic.IReadOnlyList{string}, AdaptySDK.AdaptyUICreateFlowViewParameters, System.Action{AdaptySDK.AdaptyUIFlowView, AdaptySDK.AdaptyError})"/> with <see cref="AdaptyErrorCode.WrongParam"/> before anything is sent. NaN and infinities go as the strings <c>"NaN"</c>, <c>"Infinity"</c> and <c>"-Infinity"</c>. Null sends none.</param>
        public AdaptyUICreateFlowViewParameters SetStartPayload(
            IReadOnlyDictionary<string, object> startPayload
        )
        {
            _StartPayload = Copy(startPayload);
            return this;
        }

        /// <summary>
        /// Sets <see cref="EnableSafeAreaPaddings"/>. Android only.
        /// </summary>
        /// <param name="enableSafeAreaPaddings">False to lay the view out without safe area paddings.</param>
        public AdaptyUICreateFlowViewParameters SetEnableSafeAreaPaddings(
            bool? enableSafeAreaPaddings
        )
        {
            EnableSafeAreaPaddings = enableSafeAreaPaddings;
            return this;
        }
    }
}
