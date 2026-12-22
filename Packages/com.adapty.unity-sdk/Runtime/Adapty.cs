using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using AdaptySDK.Serialization;
using Newtonsoft.Json.Linq;

namespace AdaptySDK
{
    /// <summary>
    /// The main class for interacting with the Adapty SDK.
    /// </summary>
    public static partial class Adapty
    {
        /// <summary>
        /// The version of the Adapty SDK.
        /// </summary>
        public static readonly string SDKVersion = "4.8.0";

        /// <summary>
        /// Use this method to initialize the Adapty SDK.
        /// </summary>
        /// <param name="configurationBuilder">The builder to use for the configuration.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void Activate(
            AdaptyConfiguration.Builder configurationBuilder,
            Action<AdaptyError> completionHandler
        ) => Activate(configurationBuilder.Build(), completionHandler);

        /// <summary>
        /// Use this method to initialize the Adapty SDK.
        /// </summary>
        /// <param name="configuration">The configuration to use for the SDK.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void Activate(
            AdaptyConfiguration configuration,
            Action<AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["configuration"] = AdaptyJson.ToNode(configuration);

            AdaptyRequest.SendVoid("activate", parameters, completionHandler);
        }

        /// <summary>
        /// Adapty allows you remotely configure the products that will be displayed in your app.
        /// This way you don’t have to hardcode the products and can dynamically change offers or run A/B tests without app releases.
        /// </summary>
        /// <remarks>
        /// Read more at <see href="https://adapty.io/docs/fetch-paywalls-and-products">Adapty Documentation</see>
        /// </remarks>
        /// <param name="placementId">The identifier of the desired placement. This is the value you specified when you created the placement in the Adapty Dashboard.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void GetFlow(
            string placementId,
            Action<AdaptyFlow, AdaptyError> completionHandler
        ) => GetFlow(placementId, null, null, completionHandler);

        /// <summary>
        /// Adapty allows you remotely configure the products that will be displayed in your app.
        /// This way you don’t have to hardcode the products and can dynamically change offers or run A/B tests without app releases.
        /// </summary>
        /// <remarks>
        /// Read more at <see href="https://adapty.io/docs/fetch-paywalls-and-products">Adapty Documentation</see>
        /// </remarks>
        /// <param name="placementId">The identifier of the desired placement. This is the value you specified when you created the placement in the Adapty Dashboard.</param>
        /// <param name="fetchPolicy">By default SDK will try to load data from server and will return cached data in case of failure. Otherwise use `.returnCacheDataElseLoad` to return cached data if it exists.</param>
        /// <param name="loadTimeout">The timeout for the flow loading.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void GetFlow(
            string placementId,
            AdaptyPlacementFetchPolicy fetchPolicy,
            TimeSpan? loadTimeout,
            Action<AdaptyFlow, AdaptyError> completionHandler
        )
        {
            if (placementId is null)
            {
                AdaptyRequest.FailWrongParam("get_flow", "placementId is null", completionHandler);
                return;
            }

            var parameters = new JObject();
            parameters["placement_id"] = placementId;

            if (fetchPolicy != null)
            {
                parameters["fetch_policy"] = AdaptyJson.ToNode(fetchPolicy);
            }

            if (loadTimeout.HasValue)
            {
                parameters["load_timeout"] = loadTimeout.Value.TotalSeconds;
            }

            AdaptyRequest.Send("get_flow", parameters, completionHandler);
        }

        /// <summary>
        /// This method enables you to retrieve the flow from the Default Audience without having to wait for the Adapty SDK to send all the user information required for segmentation to the server.
        /// </summary>
        /// <remarks>
        /// Read more at <see href="https://adapty.io/docs/fetch-paywalls-and-products#speed-up-flow-fetching-with-default-audience-flow">Adapty Documentation</see>
        /// </remarks>
        /// <param name="placementId">The identifier of the desired placement. This is the value you specified when you created the placement in the Adapty Dashboard.</param>
        /// <param name="fetchPolicy">By default SDK will try to load data from server and will return cached data in case of failure. Otherwise use `.returnCacheDataElseLoad` to return cached data if it exists.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void GetFlowForDefaultAudience(
            string placementId,
            AdaptyPlacementFetchPolicy fetchPolicy,
            Action<AdaptyFlow, AdaptyError> completionHandler
        )
        {
            if (placementId is null)
            {
                AdaptyRequest.FailWrongParam(
                    "get_flow_for_default_audience",
                    "placementId is null",
                    completionHandler
                );
                return;
            }

            var parameters = new JObject();
            parameters["placement_id"] = placementId;

            if (fetchPolicy != null)
            {
                parameters["fetch_policy"] = AdaptyJson.ToNode(fetchPolicy);
            }

            AdaptyRequest.Send("get_flow_for_default_audience", parameters, completionHandler);
        }

        /// <summary>
        /// Loads the flows of the given placements into the cache ahead of time, so a later
        /// <see cref="GetFlow(string, AdaptyPlacementFetchPolicy, TimeSpan?, Action{AdaptyFlow, AdaptyError})"/>
        /// returns without waiting for the network.
        /// </summary>
        /// <remarks>
        /// Only the placement data is loaded — not the view configuration or its media. A preloaded
        /// flow is read first only by a fetch with <see cref="AdaptyPlacementFetchPolicy.ReturnCacheDataElseLoad"/>
        /// or <see cref="AdaptyPlacementFetchPolicy.ReturnCacheDataIfNotExpiredElseLoad(TimeSpan)"/>,
        /// and not at all for test users; any fetch falls back to it when the network fails.
        /// The cache belongs to the current profile, so flows preloaded before <c>Identify</c> or
        /// <c>Logout</c> are not found after it. If some placements
        /// fail, the call reports <see cref="AdaptyErrorCode.NetworkFailed"/> naming them, and the
        /// ones that loaded stay cached.
        /// </remarks>
        /// <param name="placementIds">The identifiers of the placements to preload.</param>
        /// <param name="loadTimeout">How long to wait for the placements. The native default, 5 seconds, applies when null.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void PreloadFlows(
            IReadOnlyList<string> placementIds,
            TimeSpan? loadTimeout,
            Action<AdaptyError> completionHandler
        )
        {
            if (placementIds is null || placementIds.Contains(null))
            {
                AdaptyRequest.FailWrongParam(
                    "preload_flows",
                    "placementIds is null or contains null",
                    completionHandler
                );
                return;
            }

            var parameters = new JObject();
            parameters["placement_ids"] = new JArray(placementIds);

            if (loadTimeout.HasValue)
            {
                parameters["load_timeout"] = loadTimeout.Value.TotalSeconds;
            }

            AdaptyRequest.SendVoid("preload_flows", parameters, completionHandler);
        }

        /// <summary>
        /// Loads the Default Audience flows of the given placements into the cache ahead of time,
        /// for a later <see cref="GetFlowForDefaultAudience(string, AdaptyPlacementFetchPolicy, Action{AdaptyFlow, AdaptyError})"/>.
        /// </summary>
        /// <remarks>
        /// The same cache rules as <see cref="PreloadFlows(IReadOnlyList{string}, TimeSpan?, Action{AdaptyError})"/>.
        /// </remarks>
        /// <param name="placementIds">The identifiers of the placements to preload.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void PreloadFlowsForDefaultAudience(
            IReadOnlyList<string> placementIds,
            Action<AdaptyError> completionHandler
        )
        {
            if (placementIds is null || placementIds.Contains(null))
            {
                AdaptyRequest.FailWrongParam(
                    "preload_flows_for_default_audience",
                    "placementIds is null or contains null",
                    completionHandler
                );
                return;
            }

            var parameters = new JObject();
            parameters["placement_ids"] = new JArray(placementIds);

            AdaptyRequest.SendVoid("preload_flows_for_default_audience", parameters, completionHandler);
        }

        /// <summary>
        /// Fetches the products array for a given flow.
        /// </summary>
        /// <remarks>
        /// Once you have an <see cref="AdaptyFlow"/>, use this method to fetch the corresponding products with full pricing and subscription information.
        /// Read more at <see href="https://adapty.io/docs/fetch-paywalls-and-products">Adapty Documentation</see>
        /// </remarks>
        /// <param name="flow">An <see cref="AdaptyFlow"/> for which you want to get the products.</param>
        /// <param name="completionHandler">The action that will be called with the result. The result contains a list of <see cref="AdaptyPaywallProduct"/> objects.</param>
        public static void GetPaywallProducts(
            AdaptyFlow flow,
            Action<IReadOnlyList<AdaptyPaywallProduct>, AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["flow"] = AdaptyJson.ToNode(flow);

            AdaptyRequest.Send<List<AdaptyPaywallProduct>>(
                "get_paywall_products",
                parameters,
                (value, error) =>
                    completionHandler?.Invoke(
                        value is null ? null : new ReadOnlyCollection<AdaptyPaywallProduct>(value),
                        error
                    )
            );
        }

        /// <summary>
        /// Retrieves the current user profile with access levels, subscriptions, and other information.
        /// </summary>
        /// <remarks>
        /// The GetProfile method provides the most up-to-date result as it always tries to query the API.
        /// If for some reason (e.g., no internet connection), the Adapty SDK fails to retrieve information from the server, the data from cache will be returned.
        /// It is also important to note that the Adapty SDK updates the AdaptyProfile cache on a regular basis to keep this information as up-to-date as possible.
        /// Read more at <see href="https://adapty.io/docs/unity-check-subscription-status">Adapty Documentation</see>
        /// </remarks>
        /// <param name="completionHandler">The action that will be called with the result. The result contains an <see cref="AdaptyProfile"/> object.</param>
        public static void GetProfile(Action<AdaptyProfile, AdaptyError> completionHandler)
        {
            AdaptyRequest.Send("get_profile", null, completionHandler);
        }

        /// <summary>
        /// Identifies the user with their user ID in your system.
        /// </summary>
        /// <remarks>
        /// If you don't have a user ID in the SDK configuration, you can set it later at any time with this method.
        /// The most common cases are after registration/authorization when the user switches from being an anonymous user to an authenticated user.
        /// Read more at <see href="https://adapty.io/docs/unity-quickstart-identify">Adapty Documentation</see>
        /// </remarks>
        /// <param name="customerUserId">The user identifier in your system.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void Identify(string customerUserId, Action<AdaptyError> completionHandler)
        {
            Identify(customerUserId, Guid.Empty, null, completionHandler);
        }

        /// <summary>
        /// Identifies the user with their user ID and platform-specific account identifiers.
        /// </summary>
        /// <remarks>
        /// If you don't have a user ID in the SDK configuration, you can set it later at any time with this method.
        /// The most common cases are after registration/authorization when the user switches from being an anonymous user to an authenticated user.
        /// This overload allows you to provide platform-specific account identifiers for better purchase tracking.
        /// Read more at <see href="https://adapty.io/docs/unity-quickstart-identify">Adapty Documentation</see>
        /// </remarks>
        /// <param name="customerUserId">The user identifier in your system.</param>
        /// <param name="iosAppAccountToken">The UUID that you generate to associate a customer's In-App Purchase with its resulting App Store transaction (iOS only). Read more at <see href="https://developer.apple.com/documentation/appstoreserverapi/appaccounttoken">Apple Documentation</see>.</param>
        /// <param name="androidObfuscatedAccountId">The obfuscated account identifier (Android only). Read more at <see href="https://developer.android.com/google/play/billing/developer-payload#attribute">Android Documentation</see>.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void Identify(
            string customerUserId,
            Guid iosAppAccountToken,
            string androidObfuscatedAccountId,
            Action<AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();

            parameters["customer_user_id"] = customerUserId;

            var customerIdentity = new AdaptyCustomerIdentity(
                iosAppAccountToken,
                androidObfuscatedAccountId
            );

            if (!customerIdentity.IsEmpty)
            {
                parameters["parameters"] = AdaptyJson.ToNode(customerIdentity);
            }

            AdaptyRequest.SendVoid("identify", parameters, completionHandler);
        }

        /// <summary>
        /// Checks if the native Adapty SDK is activated and ready to use.
        /// </summary>
        /// <param name="completionHandler">The action that will be called with the result. The result contains a boolean value indicating whether the SDK is activated.</param>
        public static void IsActivated(Action<bool, AdaptyError> completionHandler)
        {
            AdaptyRequest.Send("is_activated", null, completionHandler);
        }

        /// <summary>
        /// Sets the log level for the Adapty SDK.
        /// </summary>
        /// <remarks>
        /// Use this method to control the verbosity of SDK logging. Available levels include Error, Warn, Info, and Verbose.
        /// </remarks>
        /// <param name="level">The <see cref="AdaptyLogLevel"/> value to set.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void SetLogLevel(AdaptyLogLevel level, Action<AdaptyError> completionHandler)
        {
            var parameters = new JObject();
            parameters["value"] = AdaptyJson.ToNode(level);

            AdaptyRequest.SendVoid("set_log_level", parameters, completionHandler);
        }

        /// <summary>
        /// Returns the current installation status of the app.
        /// </summary>
        /// <remarks>
        /// This method provides information about whether the app installation status has been determined.
        /// Read more at <see href="https://adapty.io/docs/user-acquisition">Adapty Documentation</see>
        /// </remarks>
        /// <param name="completionHandler">The action that will be called with the result. The result contains an <see cref="AdaptyInstallationStatus"/> object.</param>
        public static void GetCurrentInstallationStatus(
            Action<AdaptyInstallationStatus, AdaptyError> completionHandler
        )
        {
            AdaptyRequest.Send("get_current_installation_status", null, completionHandler);
        }

        /// <summary>
        /// Logs out the current user and clears the local profile data.
        /// </summary>
        /// <remarks>
        /// After calling this method, the SDK will create a new anonymous profile for the next user session.
        /// Read more at <see href="https://adapty.io/docs/unity-quickstart-identify#log-users-out">Adapty Documentation</see>
        /// </remarks>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void Logout(Action<AdaptyError> completionHandler)
        {
            AdaptyRequest.SendVoid("logout", null, completionHandler);
        }

        /// <summary>
        /// Creates a web URL for the paywall that can be used to display the paywall in a web view or browser.
        /// </summary>
        /// <remarks>
        /// This is useful for platforms that don't support native paywall views or for web-based implementations.
        /// Read more at <see href="https://adapty.io/docs/web-paywall">Adapty Documentation</see>
        /// </remarks>
        /// <param name="paywall">An <see cref="AdaptyFlowPaywall"/> object for which to create the web URL.</param>
        /// <param name="completionHandler">The action that will be called with the result. The result contains the web URL string.</param>
        public static void CreateWebPaywallUrl(
            AdaptyFlowPaywall paywall,
            Action<string, AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["paywall"] = AdaptyJson.ToNode(paywall);

            AdaptyRequest.Send("create_web_paywall_url", parameters, completionHandler);
        }

        /// <summary>
        /// Creates a web URL for a specific product that can be used to display the purchase page in a web view or browser.
        /// </summary>
        /// <remarks>
        /// This is useful for platforms that don't support native purchase flows or for web-based implementations.
        /// Read more at <see href="https://adapty.io/docs/web-paywall">Adapty Documentation</see>
        /// </remarks>
        /// <param name="product">An <see cref="AdaptyPaywallProduct"/> object for which to create the web URL.</param>
        /// <param name="completionHandler">The action that will be called with the result. The result contains the web URL string.</param>
        public static void CreateWebPaywallUrl(
            AdaptyPaywallProduct product,
            Action<string, AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["product"] = AdaptyJson.ToNode(new AdaptyPaywallProductRequest(product));

            AdaptyRequest.Send("create_web_paywall_url", parameters, completionHandler);
        }

        /// <summary>
        /// Opens the paywall in a web view or browser.
        /// </summary>
        /// <remarks>
        /// This method opens the web paywall URL in the default browser or web view.
        /// Read more at <see href="https://adapty.io/docs/web-paywall">Adapty Documentation</see>
        /// </remarks>
        /// <param name="paywall">An <see cref="AdaptyFlowPaywall"/> object to open.</param>
        /// <param name="openIn">Controls whether to open in external browser or in-app browser. Default is <see cref="AdaptyWebPresentation.ExternalBrowser"/>.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void OpenWebPaywall(
            AdaptyFlowPaywall paywall,
            AdaptyWebPresentation openIn,
            Action<AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["paywall"] = AdaptyJson.ToNode(paywall);
            parameters["open_in"] = AdaptyJson.ToNode(openIn);

            AdaptyRequest.SendVoid("open_web_paywall", parameters, completionHandler);
        }

        /// <summary>
        /// Opens the product purchase page in a web view or browser.
        /// </summary>
        /// <remarks>
        /// This method opens the web purchase URL for the specific product in the default browser or web view.
        /// Read more at <see href="https://adapty.io/docs/web-paywall">Adapty Documentation</see>
        /// </remarks>
        /// <param name="product">An <see cref="AdaptyPaywallProduct"/> object to open.</param>
        /// <param name="openIn">Controls whether to open in external browser or in-app browser. Default is <see cref="AdaptyWebPresentation.ExternalBrowser"/>.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void OpenWebPaywall(
            AdaptyPaywallProduct product,
            AdaptyWebPresentation openIn,
            Action<AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["product"] = AdaptyJson.ToNode(new AdaptyPaywallProductRequest(product));
            parameters["open_in"] = AdaptyJson.ToNode(openIn);

            AdaptyRequest.SendVoid("open_web_paywall", parameters, completionHandler);
        }

        /// <summary>
        /// Call this method to notify Adapty SDK, that particular flow was shown to user.
        /// </summary>
        /// <remarks>
        /// Adapty helps you to measure the performance of the flows.
        /// We automatically collect all the metrics related to purchases except for flow views.
        /// This is because only you know when the flow was shown to a customer. Whenever you show a flow to your user, call .LogShowFlow(flow) to log the event, and it will be accumulated in the flow metrics.
        /// Read more on the <see href="https://adapty.io/docs/present-remote-config-paywalls-unity#track-paywall-view-events">Adapty Documentation</see>
        /// </remarks>
        /// <param name="flow">An [AdaptyFlow] object.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void LogShowFlow(AdaptyFlow flow, Action<AdaptyError> completionHandler)
        {
            var parameters = new JObject();
            parameters["flow"] = AdaptyJson.ToNode(flow);

            AdaptyRequest.SendVoid("log_show_flow", parameters, completionHandler);
        }

        /// <summary>
        /// Updates the current user's refund data collection consent for App Store purchases.
        /// </summary>
        /// <remarks>
        /// This method is iOS-only and allows you to manage user consent for refund data collection.
        /// On other platforms the call does nothing and completes without an error.
        /// Read more on the <see href="https://adapty.io/docs/refund-saver#obtain-user-consent">Adapty Documentation</see>
        /// </remarks>
        /// <param name="consent">A boolean value indicating whether the user gave consent for refund data collection.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void UpdateAppStoreCollectingRefundDataConsent(
            Boolean consent,
            Action<AdaptyError> completionHandler
        )
        {
#if UNITY_IOS || UNITY_EDITOR
            var parameters = new JObject();
            parameters["consent"] = consent;

            AdaptyRequest.SendVoid("update_collecting_refund_data_consent", parameters, completionHandler);
#else
            AdaptyCallbacks.InvokeSafe(
                () => completionHandler?.Invoke(null),
                $"Failed to invoke completionHandler in {nameof(UpdateAppStoreCollectingRefundDataConsent)}(..)"
            );
#endif
        }

        /// <summary>
        /// Sets the refund preference individually for the current user.
        /// </summary>
        /// <remarks>
        /// This method is iOS-only and allows you to set how refunds should be handled for a specific user.
        /// On other platforms the call does nothing and completes without an error.
        /// Read more on the <see href="https://adapty.io/docs/refund-saver#set-refund-behavior-for-a-specific-user-in-the-sdk">Adapty Documentation</see>
        /// </remarks>
        /// <param name="refundPreference">The <see cref="AdaptyRefundPreference"/> value to set. A null fails the call with <see cref="AdaptyErrorCode.WrongParam"/> on every platform.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void UpdateAppStoreRefundPreference(
            AdaptyRefundPreference refundPreference,
            Action<AdaptyError> completionHandler
        )
        {
            if (refundPreference is null)
            {
                AdaptyRequest.FailWrongParam(
                    "update_refund_preference",
                    "refundPreference is null",
                    completionHandler
                );
                return;
            }

#if UNITY_IOS || UNITY_EDITOR
            var parameters = new JObject();
            parameters["refund_preference"] = refundPreference.RawValue;

            AdaptyRequest.SendVoid("update_refund_preference", parameters, completionHandler);
#else
            AdaptyCallbacks.InvokeSafe(
                () => completionHandler?.Invoke(null),
                $"Failed to invoke completionHandler in {nameof(UpdateAppStoreRefundPreference)}(..)"
            );
#endif
        }

        /// <summary>
        /// Fetches the current user's Refund Saver settings as they are stored on the Adapty server.
        /// </summary>
        /// <remarks>
        /// This method is iOS-only. On other platforms the call completes with null and no error:
        /// Refund Saver is an App Store feature.
        /// Values sent with <see cref="UpdateAppStoreCollectingRefundDataConsent(bool, Action{AdaptyError})"/>
        /// and <see cref="UpdateAppStoreRefundPreference(AdaptyRefundPreference, Action{AdaptyError})"/>
        /// are stored on the server at least 15 minutes after they are sent, so the settings do not
        /// reflect a recent update yet.
        /// Read more on the <see href="https://adapty.io/docs/refund-saver">Adapty Documentation</see>
        /// </remarks>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void GetServerRefundSaverSettings(
            Action<AdaptyRefundSaverSettings, AdaptyError> completionHandler
        )
        {
#if UNITY_IOS || UNITY_EDITOR
            AdaptyRequest.Send("get_server_refund_saver_settings", null, completionHandler);
#else
            AdaptyCallbacks.InvokeSafe(
                () => completionHandler?.Invoke(null, null),
                $"Failed to invoke completionHandler in {nameof(GetServerRefundSaverSettings)}(..)"
            );
#endif
        }

        /// <summary>
        /// Makes a purchase for the specified product.
        /// </summary>
        /// <remarks>
        /// This method initiates the purchase flow for a product. The result contains information about the purchase status.
        /// The product is bought on its own billing plan, <see cref="AdaptySubscription.PricingTerms"/> — there is
        /// nothing to choose here. A plan other than up front needs iOS 26.4+ and an app built with Xcode 26.5+;
        /// on Android and below iOS 26.4 subscriptions are bought up front.
        /// Read more on the <see href="https://adapty.io/docs/unity-making-purchases">Adapty Documentation</see>
        /// </remarks>
        /// <param name="product">An <see cref="AdaptyPaywallProduct"/> object retrieved from the paywall.</param>
        /// <param name="purchaseParameters">Android only. An optional <see cref="AdaptyPurchaseParameters"/> object containing purchase configuration (e.g., subscription update parameters, offer personalization, etc.). Ignored on iOS.</param>
        /// <param name="completionHandler">The action that will be called with the result. The result contains an <see cref="AdaptyPurchaseResult"/> object.</param>
        public static void MakePurchase(
            AdaptyPaywallProduct product,
            AdaptyPurchaseParameters purchaseParameters,
            Action<AdaptyPurchaseResult, AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["product"] = AdaptyJson.ToNode(new AdaptyPaywallProductRequest(product));
            if (purchaseParameters != null)
            {
                parameters["parameters"] = AdaptyJson.ToNode(purchaseParameters);
            }

            AdaptyRequest.Send("make_purchase", parameters, completionHandler);
        }

        /// <summary>
        /// Completes a promoted purchase the user started from the App Store product page. iOS only.
        /// </summary>
        /// <remarks>
        /// Promoted in-app purchases are an App Store feature; on other platforms the completion
        /// handler reports an error.
        /// Pass the product the listener received as it is: on iOS its product, billing plan and
        /// offer are looked up in the store again and bought. A win-back offer the store does not list
        /// among the product's offers fails the call before the purchase starts.
        /// Read more on the <see href="https://adapty.io/docs/promoted-purchases">Adapty Documentation</see>
        /// </remarks>
        /// <param name="product">An <see cref="AdaptyPromotedProduct"/> object received through <see cref="IAdaptyEventListener.OnReceivePromotedPurchase(AdaptyPromotedProduct)"/>.</param>
        /// <param name="completionHandler">The action that will be called with the result. The result contains an <see cref="AdaptyPurchaseResult"/> object.</param>
        public static void MakePromotedPurchase(
            AdaptyPromotedProduct product,
            Action<AdaptyPurchaseResult, AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["product"] = AdaptyJson.ToNode(new AdaptyPromotedProductRequest(product));

            AdaptyRequest.Send("make_promoted_purchase", parameters, completionHandler);
        }

        /// <summary>
        /// Presents the App Store code redemption sheet, enabling the user to redeem promotional codes.
        /// </summary>
        /// <remarks>
        /// This method is iOS-only and presents the native App Store code redemption interface.
        /// On other platforms the call does nothing and completes without an error.
        /// Read more at <see href="https://developer.apple.com/documentation/storekit/appstore/presentoffercoderedeemsheet(in:)">Apple Documentation</see>
        /// </remarks>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void PresentCodeRedemptionSheet(Action<AdaptyError> completionHandler)
        {
#if UNITY_IOS || UNITY_EDITOR
            AdaptyRequest.SendVoid("present_code_redemption_sheet", null, completionHandler);
#else
            AdaptyCallbacks.InvokeSafe(
                () => completionHandler?.Invoke(null),
                $"Failed to invoke completionHandler in {nameof(PresentCodeRedemptionSheet)}(..)"
            );
#endif
        }

        /// <summary>
        /// The kinds of App Store messages held for <see cref="ShowStoreMessages(IReadOnlyList{AdaptyStoreMessageType}, Action{AdaptyError})"/>.
        /// </summary>
        /// <remarks>
        /// iOS 16+ only, and only with <see cref="AdaptyStoreMessagesHandling.Manual"/> in the
        /// configuration — otherwise, and until activation has finished, the list is empty. On
        /// iOS 15 the call fails. On other platforms it completes with a null list and no error:
        /// Google Play does not tell what it holds.
        /// </remarks>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void GetPendingStoreMessageTypes(
            Action<IReadOnlyList<AdaptyStoreMessageType>, AdaptyError> completionHandler
        )
        {
#if UNITY_IOS || UNITY_EDITOR
            AdaptyRequest.Send<List<string>>(
                "get_pending_store_message_types",
                null,
                (value, error) =>
                    completionHandler?.Invoke(
                        value?.ConvertAll(type => new AdaptyStoreMessageType(type)).AsReadOnly(),
                        error
                    )
            );
#else
            AdaptyCallbacks.InvokeSafe(
                () => completionHandler?.Invoke(null, null),
                $"Failed to invoke completionHandler in {nameof(GetPendingStoreMessageTypes)}(..)"
            );
#endif
        }

        /// <summary>
        /// Shows the store messages held back by <see cref="AdaptyStoreMessagesHandling.Manual"/>.
        /// </summary>
        /// <remarks>
        /// On iOS 16+ the App Store messages of the given kinds are shown one after another; one
        /// that fails to show stays pending for the next call. On iOS 15 the call fails, and until
        /// activation has finished there is nothing to show. It fails with
        /// <see cref="AdaptyErrorCode.OperationInProgress"/> while an earlier call is still
        /// showing messages, and with <see cref="AdaptyErrorCode.ResolverFailure"/> when there is
        /// no active window scene to show them in. On Android the Google Play in-app messages are
        /// shown and the filter is not sent.
        /// </remarks>
        /// <param name="iosFilter">The kinds to show on iOS. Null shows every kind, including ones this SDK does not name; an empty list shows none.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void ShowStoreMessages(
            IReadOnlyList<AdaptyStoreMessageType> iosFilter,
            Action<AdaptyError> completionHandler
        )
        {
            if (iosFilter != null && iosFilter.Contains(null))
            {
                AdaptyRequest.FailWrongParam(
                    "show_store_messages",
                    "iosFilter contains null",
                    completionHandler
                );
                return;
            }

            var parameters = new JObject();
#if UNITY_IOS || UNITY_EDITOR
            if (iosFilter != null)
            {
                var filter = new JArray();
                foreach (var type in iosFilter)
                {
                    filter.Add(type.RawValue);
                }
                parameters["filter"] = filter;
            }
#endif

            AdaptyRequest.SendVoid("show_store_messages", parameters, completionHandler);
        }

        /// <summary>
        /// Reports a transaction to Adapty in Observer mode.
        /// </summary>
        /// <remarks>
        /// In Observer mode, Adapty SDK doesn't know where the purchase was made from.
        /// If you display products using Adapty Paywalls or A/B Tests, you can manually assign a variation to the purchase.
        /// After doing this, you'll be able to see metrics in the Adapty Dashboard.
        /// Read more at <see href="https://adapty.io/docs/observer-vs-full-mode">Adapty Documentation</see>
        /// </remarks>
        /// <param name="transactionId">A string identifier of your purchased transaction. For iOS, use the identifier of the StoreKit transaction: <see href="https://developer.apple.com/documentation/storekit/skpaymenttransaction">SKPaymentTransaction</see> (StoreKit 1) or <see href="https://developer.apple.com/documentation/storekit/transaction">Transaction</see> (StoreKit 2). For Android, use the order ID from the purchase object (`purchase.getOrderId()`).</param>
        /// <param name="variationId">An optional string identifier of the variation. You can get it using the <see cref="AdaptyFlow.VariationId"/> property of <see cref="AdaptyFlow"/>.</param>
        /// <param name="appleJWSTransaction">iOS only. The JWS (`VerificationResult.jwsRepresentation`) of the StoreKit 2 transaction <paramref name="transactionId"/> identifies, when your purchase library provides it; to pass it without a variation, pass null as <paramref name="variationId"/>. Sent as is, except that an empty string is not sent; not sent on Android.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void ReportTransaction(
            string transactionId,
            string variationId,
            string appleJWSTransaction,
            Action<AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["transaction_id"] = transactionId;
            if (variationId != null)
            {
                parameters["variation_id"] = variationId;
            }
#if UNITY_IOS || UNITY_EDITOR
            if (!string.IsNullOrEmpty(appleJWSTransaction))
            {
                parameters["apple_jws_transaction"] = appleJWSTransaction;
            }
#endif

            AdaptyRequest.SendVoid("report_transaction", parameters, completionHandler);
        }

        /// <summary>
        /// Restores previous purchases made by the user.
        /// </summary>
        /// <remarks>
        /// This method restores all previous purchases and returns an <see cref="AdaptyProfile"/> object containing information about access levels, subscriptions, and non-subscription purchases.
        /// Generally, you only need to check the access level status to determine whether the user has premium access to the app.
        /// Read more at <see href="https://adapty.io/docs/unity-restore-purchase">Adapty Documentation</see>
        /// </remarks>
        /// <param name="completionHandler">The action that will be called with the result. The result contains an <see cref="AdaptyProfile"/> object.</param>
        public static void RestorePurchases(Action<AdaptyProfile, AdaptyError> completionHandler)
        {
            AdaptyRequest.Send("restore_purchases", null, completionHandler);
        }

        /// <summary>
        /// Returns the version of the native Adapty SDK (iOS or Android).
        /// </summary>
        /// <remarks>
        /// This method returns the version string of the underlying native SDK, which may differ from the Unity wrapper version.
        /// </remarks>
        /// <param name="completionHandler">The action that will be called with the result. The result contains the native SDK version string.</param>
        public static void GetNativeSDKVersion(Action<string, AdaptyError> completionHandler)
        {
            AdaptyRequest.Send("get_sdk_version", null, completionHandler);
        }

        /// <summary>
        /// Sets fallback paywalls that will be used when there's no internet connection or when the Adapty backend is unavailable.
        /// </summary>
        /// <remarks>
        /// Adapty allows you to provide fallback paywalls that will be used when a user opens the app for the first time and there's no internet connection, or in the rare case when the Adapty backend is down and there's no cache on the device.
        /// You should pass exactly the same payload you're getting from the Adapty backend. You can copy it from the Adapty Dashboard.
        /// The fallback paywalls file should be placed in the <c>StreamingAssets</c> folder in your Unity project.
        /// Read more on the <see href="https://adapty.io/docs/unity-use-fallback-paywalls">Adapty Documentation</see>
        /// </remarks>
        /// <param name="fileName">The name of the fallback paywalls file. The file should be placed in the <c>StreamingAssets</c> folder in your Unity project.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void SetFallback(string fileName, Action<AdaptyError> completionHandler)
        {
            var parameters = new JObject();

#if UNITY_IOS && !UNITY_EDITOR
            parameters["path"] = UnityEngine.Application.dataPath + "/Raw/" + fileName;
#elif UNITY_ANDROID && !UNITY_EDITOR
            parameters["path"] = "jar:file://" + UnityEngine.Application.dataPath + "!/assets/" + fileName;
#endif

            AdaptyRequest.SendVoid("set_fallback", parameters, completionHandler);
        }

        /// <summary>
        /// Sets integration identifiers for the profile to integrate with third-party analytics and attribution services.
        /// </summary>
        /// <remarks>
        /// Integration identifiers allow you to link Adapty profiles with external services like analytics platforms or attribution providers.
        /// </remarks>
        /// <param name="key">The identifier key of the integration (e.g., "amplitude_user_id", "mixpanel_distinct_id").</param>
        /// <param name="value">The value of the integration identifier.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void SetIntegrationIdentifier(
            string key,
            string value,
            Action<AdaptyError> completionHandler
        )
        {
            if (key is null)
            {
                AdaptyRequest.FailWrongParam(
                    "set_integration_identifiers",
                    "key is null",
                    completionHandler
                );
                return;
            }

            var parameters = new JObject();
            var identifier = new JObject { [key] = value };
            parameters["key_values"] = identifier;

            AdaptyRequest.SendVoid("set_integration_identifiers", parameters, completionHandler);
        }

        /// <summary>
        /// Updates external attribution data for the profile to track user acquisition sources.
        /// </summary>
        /// <remarks>
        /// This method allows you to send attribution data from external providers (e.g., AppsFlyer, Adjust, Branch) to Adapty.
        /// Read more on the <see href="https://adapty.io/docs/attribution-integration">Adapty Documentation</see>
        /// </remarks>
        /// <param name="jsonString">A serialized JSON string containing attribution (conversion) data from the attribution provider. This overload is for providers that hand the data over already serialized — AppsFlyer's conversion data callback, for one; the dictionary overload is the default path.</param>
        /// <param name="provider">The external attribution provider: one of the <see cref="AdaptyExternalAttributionProvider"/> instances, or one constructed for a provider the backend added later.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void UpdateExternalAttribution(
            string jsonString,
            AdaptyExternalAttributionProvider provider,
            Action<AdaptyError> completionHandler
        )
        {
            if (provider is null)
            {
                AdaptyRequest.FailWrongParam(
                    "update_external_attribution_data",
                    "provider is null",
                    completionHandler
                );
                return;
            }

            var parameters = new JObject();
            parameters["attribution"] = jsonString;
            parameters["provider"] = provider.RawValue;

            AdaptyRequest.SendVoid("update_external_attribution_data", parameters, completionHandler);
        }

        /// <summary>
        /// Updates the user profile with optional attributes such as email, phone number, name, etc.
        /// </summary>
        /// <remarks>
        /// You can use these attributes to create user <see href="https://adapty.io/docs/segments">segments</see> or view them in the CRM.
        /// Use <see cref="AdaptyProfileParameters.Builder"/> to build the parameters object.
        /// Read more at <see href="https://adapty.io/docs/unity-setting-user-attributes">Adapty Documentation</see>
        /// </remarks>
        /// <param name="param">An <see cref="AdaptyProfileParameters"/> object containing the attributes to update. Use <see cref="AdaptyProfileParameters.Builder"/> to build this object.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void UpdateProfile(
            AdaptyProfileParameters param,
            Action<AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["params"] = AdaptyJson.ToNode(param);

            AdaptyRequest.SendVoid("update_profile", parameters, completionHandler);
        }
    }

    /// <summary>
    /// Building, presenting and dismissing the views that render a flow.
    /// </summary>
    public static partial class AdaptyUI
    {
        /// <summary>
        /// Creates a flow view from an AdaptyFlow object.
        /// </summary>
        /// <param name="flow">An <see cref="AdaptyFlow"/> object for which you are trying to create a view.</param>
        /// <param name="preferredLocales">
        /// Locale identifiers in order of preference, such as <c>new[] { "pt-BR", "en" }</c> (a LINQ
        /// query or a set needs <c>.ToList()</c>): usually
        /// the languages of your app or of the device. The flow localization is chosen from them by
        /// <see cref="AdaptyUICreateFlowViewParameters.LocalizationStrategy"/>. An empty list builds
        /// the view in the flow's default localization; null or blank identifiers are skipped. Up to
        /// 4.4 a view built without a locale was requested in <c>en</c>; pass <c>"en"</c> to keep that.
        /// </param>
        /// <param name="optionalParameters">An optional <see cref="AdaptyUICreateFlowViewParameters"/> object that contains optional parameters like localization strategy, load timeout, custom tags, custom timers, product purchase parameters, custom assets and the start payload.</param>
        /// <param name="completionHandler">The action that will be called with the result. The result contains an <see cref="AdaptyUIFlowView"/> object. A null <paramref name="preferredLocales"/> fails with <see cref="AdaptyErrorCode.WrongParam"/>.</param>
        /// <remarks>
        /// Right after receiving an <see cref="AdaptyFlow"/>, you can create the corresponding <see cref="AdaptyUIFlowView"/> to present it afterwards.
        /// Read more at <see href="https://adapty.io/docs/unity-quickstart-paywalls">Adapty Documentation</see>.
        /// A flow is localized when its view is built, not when the flow is fetched: this is the
        /// only place that selects the localization. <see cref="AdaptyUIFlowView.Locale"/> is the
        /// localization the view was built with. Read more at
        /// <see href="https://adapty.io/docs/unity-localizations-and-locale-codes">Adapty Documentation</see>.
        /// </remarks>
        public static void CreateFlowView(
            AdaptyFlow flow,
            IReadOnlyList<string> preferredLocales,
            AdaptyUICreateFlowViewParameters optionalParameters,
            Action<AdaptyUIFlowView, AdaptyError> completionHandler
        )
        {
            if (preferredLocales is null)
            {
                AdaptyRequest.FailWrongParam(
                    "adapty_ui_create_flow_view",
                    "preferredLocales is null: pass an empty list for the flow's default localization",
                    completionHandler
                );
                return;
            }

            // The contract requires localization_strategy, so a call without parameters sends the
            // default rather than omitting it.
            var viewParameters = optionalParameters ?? new AdaptyUICreateFlowViewParameters();

            var parameters = new JObject();
            parameters["flow"] = AdaptyJson.ToNode(flow);
            // Blank identifiers are dropped, as the native SDKs do, so a null string variable
            // wrapped in an array means no preference rather than an error.
            parameters["preferred_locales"] = new JArray(
                preferredLocales.Where(l => !string.IsNullOrWhiteSpace(l)).Select(l => l.Trim()).ToArray()
            );

            // The optional parameters are contract members of the same request object, not a
            // nested one, so the serialized form is merged in rather than added under a key.
            foreach (var entry in (JObject)AdaptyJson.ToNode(viewParameters))
            {
                parameters[entry.Key] = entry.Value;
            }

            var customResolver = viewParameters.LocalizationStrategy.CustomResolver;
            if (customResolver is null)
            {
                AdaptyRequest.Send(
                    "adapty_ui_create_flow_view",
                    WithStartPayload(parameters, viewParameters.StartPayload),
                    completionHandler
                );
                return;
            }

            // Registered before the request leaves, since the native side asks while building the
            // view, and removed when the request completes, on either outcome.
            var resolverId = AdaptyUILocalizationResolvers.Register(customResolver);
            ((JObject)parameters["localization_strategy"])["custom_id"] = resolverId;

            AdaptyRequest.Send<AdaptyUIFlowView>(
                "adapty_ui_create_flow_view",
                WithStartPayload(parameters, viewParameters.StartPayload),
                (view, error) =>
                {
                    AdaptyUILocalizationResolvers.Unregister(resolverId);
                    completionHandler?.Invoke(view, error);
                }
            );
        }

        // The start payload is the app's own graph, so it rides in a dictionary rather than in the
        // JObject: the transport encodes it inside its guard, and a graph it cannot write fails the
        // call with WrongParam instead of throwing out of CreateFlowView, as SendAppMessage does.
        private static object WithStartPayload(
            JObject parameters,
            IReadOnlyDictionary<string, object> startPayload
        )
        {
            if (startPayload is null)
            {
                return parameters;
            }

            var request = new Dictionary<string, object>();
            foreach (var entry in parameters)
            {
                request[entry.Key] = entry.Value;
            }
            request["start_payload"] = startPayload;
            return request;
        }

        /// <summary>
        /// Dismisses the flow view, and releases it unless asked to keep it.
        /// </summary>
        /// <remarks>
        /// A released view cannot be presented again — create a new one via <see cref="CreateFlowView(AdaptySDK.AdaptyFlow, System.Collections.Generic.IReadOnlyList{string}, AdaptySDK.AdaptyUICreateFlowViewParameters, System.Action{AdaptySDK.AdaptyUIFlowView, AdaptySDK.AdaptyError})"/>.
        /// A kept view (<paramref name="destroy"/> false) can be presented again with
        /// <see cref="PresentFlowView(AdaptyUIFlowView, Action{AdaptyError})"/> and resumes where
        /// it was; its events keep arriving with the same <see cref="AdaptyUIFlowView.Id"/>. It
        /// stays in memory until <see cref="DestroyFlowView(AdaptyUIFlowView, Action{AdaptyError})"/>
        /// is called, so call it once the view is no longer needed.
        /// </remarks>
        /// <param name="view">An <see cref="AdaptyUIFlowView"/> object representing the view to dismiss.</param>
        /// <param name="destroy">Whether to release the view once it is dismissed.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void DismissFlowView(
            AdaptyUIFlowView view,
            bool destroy,
            Action<AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["id"] = view.Id;
            parameters["destroy"] = destroy;

            AdaptyRequest.SendVoid("adapty_ui_dismiss_flow_view", parameters, completionHandler);
        }

        /// <summary>
        /// Releases a flow view kept by <see cref="DismissFlowView(AdaptyUIFlowView, bool, Action{AdaptyError})"/>
        /// with <c>destroy</c> false.
        /// </summary>
        /// <remarks>
        /// A view still on screen is dismissed first. Any call on a released view fails with
        /// <see cref="AdaptyErrorCode.WrongParam"/>: the view is not found.
        /// </remarks>
        /// <param name="view">An <see cref="AdaptyUIFlowView"/> object representing the view to release.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void DestroyFlowView(
            AdaptyUIFlowView view,
            Action<AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["id"] = view.Id;

            AdaptyRequest.SendVoid("adapty_ui_destroy_flow_view", parameters, completionHandler);
        }

        /// <summary>
        /// Sends an object to the script of a flow view, which receives it as the
        /// <c>applicationMsg</c> event.
        /// </summary>
        /// <remarks>
        /// Once <see cref="IAdaptyFlowsEventsListener.FlowViewDidAppear(AdaptyUIFlowView)"/> has
        /// reported the view, a message is sure to arrive. On Android a message sent before the view
        /// was first presented, or after the SDK discarded the flow's state, is dropped and the call
        /// still succeeds; one sent after
        /// <see cref="PresentFlowView(AdaptyUIFlowView, AdaptyUIIOSPresentationStyle, Action{AdaptyError})"/>
        /// while the script is still loading waits for it. Success means the message was passed to
        /// the flow, not that the script handled it; when the order matters, wait for each call to
        /// complete before sending the next. On iOS below 16 the call fails with
        /// <see cref="AdaptyErrorCode.PlatformNotSupported"/>, and for a view that is gone with
        /// <see cref="AdaptyErrorCode.WrongParam"/>. No id comes back: to match a reply from the
        /// script with a message, put an id of your own in the payload.
        /// </remarks>
        /// <param name="view">The flow view whose script receives the message.</param>
        /// <param name="payload">The message: strings, booleans, numbers, nulls, lists and nested dictionaries with string keys. A graph that cannot be written as JSON, such as one that contains itself, fails the call with <see cref="AdaptyErrorCode.WrongParam"/> before anything is sent. NaN and infinities go as the strings <c>"NaN"</c>, <c>"Infinity"</c> and <c>"-Infinity"</c>.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void SendAppMessage(
            AdaptyUIFlowView view,
            IReadOnlyDictionary<string, object> payload,
            Action<AdaptyError> completionHandler
        )
        {
            if (view is null || payload is null)
            {
                AdaptyRequest.FailWrongParam(
                    "adapty_ui_send_app_message",
                    view is null ? "view is null" : "payload is null",
                    completionHandler
                );
                return;
            }

            // A dictionary rather than a JObject, so the payload is encoded inside the transport's
            // guard and a graph it cannot write is reported like any other wrong argument.
            var parameters = new Dictionary<string, object>
            {
                ["id"] = view.Id,
                ["message_id"] = Guid.NewGuid().ToString("N"),
                ["payload"] = payload,
            };

            AdaptyRequest.SendVoid("adapty_ui_send_app_message", parameters, completionHandler);
        }

        /// <summary>
        /// Call this function if you wish to present the view.
        /// </summary>
        /// <param name="view">an [AdaptyUIFlowView] object, for which is representing the view.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void PresentFlowView(
            AdaptyUIFlowView view,
            Action<AdaptyError> completionHandler
        )
        {
            PresentFlowView(view, AdaptyUIIOSPresentationStyle.FullScreen, completionHandler);
        }

        /// <summary>
        /// Call this function if you wish to present the view.
        /// </summary>
        /// <param name="view">an [AdaptyUIFlowView] object, for which is representing the view.</param>
        /// <param name="iosPresentationStyle">an [AdaptyUIIOSPresentationStyle] object, for which is representing the iOS presentation style.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void PresentFlowView(
            AdaptyUIFlowView view,
            AdaptyUIIOSPresentationStyle iosPresentationStyle,
            Action<AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["id"] = view.Id;
            parameters["ios_presentation_style"] = AdaptyJson.ToNode(iosPresentationStyle);

            AdaptyRequest.SendVoid("adapty_ui_present_flow_view", parameters, completionHandler);
        }

        /// <summary>
        /// Presents a dialog on the flow view.
        /// </summary>
        /// <remarks>
        /// This method shows a dialog with custom configuration on the flow view. The dialog can be used for various purposes like showing terms, privacy policy, or custom messages.
        /// </remarks>
        /// <param name="view">An <see cref="AdaptyUIFlowView"/> object representing the view on which to show the dialog.</param>
        /// <param name="configuration">An <see cref="AdaptyUIDialogConfiguration"/> object that contains the dialog configuration.</param>
        /// <param name="completionHandler">The action that will be called with the result. The result contains the <see cref="AdaptyUIDialogActionType"/> indicating which action was taken.</param>
        public static void ShowDialog(
            AdaptyUIFlowView view,
            AdaptyUIDialogConfiguration configuration,
            Action<AdaptyUIDialogActionType, AdaptyError> completionHandler
        )
        {
            ShowDialog(view.Id, configuration, completionHandler);
        }

        private static void ShowDialog(
            string viewId,
            AdaptyUIDialogConfiguration configuration,
            Action<AdaptyUIDialogActionType, AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["id"] = viewId;
            parameters["configuration"] = AdaptyJson.ToNode(configuration);

            AdaptyRequest.Send("adapty_ui_show_dialog", parameters, completionHandler);
        }

        /// <summary>
        /// Opens the URL natively, honoring the presentation option.
        /// </summary>
        /// <remarks>
        /// This is the same handling the SDK applies by default to <c>open_url</c> user actions. Use it when you override <see cref="IAdaptyFlowsEventsListener.FlowViewDidPerformAction(AdaptyUIFlowView, AdaptyUIUserAction)"/> and want to keep the default URL behavior.
        /// </remarks>
        /// <param name="url">The URL to open.</param>
        /// <param name="openIn">Controls whether to open in external browser or in-app browser. Default is <see cref="AdaptyWebPresentation.ExternalBrowser"/>.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void OpenUrl(
            string url,
            AdaptyWebPresentation openIn,
            Action<AdaptyError> completionHandler
        )
        {
            var parameters = new JObject();
            parameters["url"] = url;
            parameters["open_in"] = AdaptyJson.ToNode(openIn);

            AdaptyRequest.SendVoid("adapty_ui_open_url", parameters, completionHandler);
        }

        /// <summary>
        /// Requests a native store review prompt (App Store / Google Play in-app review).
        /// </summary>
        /// <remarks>
        /// This is the same handling the SDK applies by default to the flow app review request. Use it when you override <see cref="IAdaptyUISystemRequestsHandler.FlowViewDidRequestAppReview(AdaptyUIFlowView)"/> and want to keep the default behavior.
        /// </remarks>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void RequestAppReview(Action<AdaptyError> completionHandler)
        {
            AdaptyRequest.SendVoid("adapty_ui_request_app_review", null, completionHandler);
        }

        // The senders behind the delegates the SDK hands to app code, which the app may invoke from
        // any thread - hence the hop, see Adapty.RunOnMainThread.

        internal static void FlowViewAnswerPermission(string eventId, bool granted, string detail)
        {
            Adapty.RunOnMainThread(() =>
            {
                var parameters = new JObject();
                parameters["event_id"] = eventId;
                parameters["status"] = granted ? "granted" : "denied";
                if (detail != null)
                {
                    parameters["detail"] = detail;
                }

                AdaptyRequest.SendVoid(
                    "flow_view_did_answer_permission",
                    parameters,
                    (error) => LogRoundTripError("flow_view_did_answer_permission", error)
                );
            });
        }

        // The answer to flow_view_did_ask_localization. Sent from the dispatcher, which is already
        // on the main thread; the hop only keeps the three answers on one route.
        internal static void FlowViewAnswerLocalization(string eventId, string result)
        {
            Adapty.RunOnMainThread(() =>
            {
                var parameters = new JObject();
                parameters["event_id"] = eventId;
                if (result != null)
                {
                    parameters["result"] = result;
                }

                AdaptyRequest.SendVoid(
                    "flow_view_did_answer_localization",
                    parameters,
                    (error) => LogRoundTripError("flow_view_did_answer_localization", error)
                );
            });
        }

        internal static void SendObserverEvent(string method, string eventId)
        {
            Adapty.RunOnMainThread(() =>
            {
                var parameters = new JObject();
                parameters["event_id"] = eventId;

                AdaptyRequest.SendVoid(method, parameters, (error) => LogRoundTripError(method, error));
            });
        }

        private static void LogRoundTripError(string method, AdaptyError error)
        {
            if (error == null)
            {
                return;
            }

            UnityEngine.Debug.LogError(
                string.Format(
                    "[Adapty] '{0}' failed: {1}. The flow may stay blocked waiting for this answer.",
                    method,
                    error
                )
            );
        }
    }
}
