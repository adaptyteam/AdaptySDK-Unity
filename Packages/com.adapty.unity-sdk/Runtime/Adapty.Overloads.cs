using System;
using System.Collections.Generic;
using AdaptySDK.Serialization;

namespace AdaptySDK
{
    public static partial class Adapty
    {
        /// <summary>
        /// This method enables you to retrieve the flow from the Default Audience without having to wait for the Adapty SDK to send all the user information required for segmentation to the server.
        /// </summary>
        /// <remarks>
        /// Read more at <see href="https://adapty.io/docs/fetch-paywalls-and-products-unity">Adapty Documentation</see>
        /// </remarks>
        /// <param name="placementId">The identifier of the desired placement. This is the value you specified when you created the placement in the Adapty Dashboard.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void GetFlowForDefaultAudience(
            string placementId,
            Action<AdaptyFlow, AdaptyError> completionHandler
        ) => GetFlowForDefaultAudience(placementId, null, completionHandler);

        /// <summary>
        /// Loads the flows of the given placements into the cache ahead of time, with the native
        /// default timeout of 5 seconds.
        /// </summary>
        /// <remarks>
        /// See <see cref="PreloadFlows(IReadOnlyList{string}, TimeSpan?, Action{AdaptyError})"/>.
        /// </remarks>
        /// <param name="placementIds">The identifiers of the placements to preload.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void PreloadFlows(
            IReadOnlyList<string> placementIds,
            Action<AdaptyError> completionHandler
        ) => PreloadFlows(placementIds, null, completionHandler);

        /// <summary>
        /// Shows every store message held back by <see cref="AdaptyStoreMessagesHandling.Manual"/>.
        /// </summary>
        /// <remarks>
        /// See <see cref="ShowStoreMessages(IReadOnlyList{AdaptyStoreMessageType}, Action{AdaptyError})"/>.
        /// </remarks>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void ShowStoreMessages(Action<AdaptyError> completionHandler) =>
            ShowStoreMessages(null, completionHandler);

        /// <summary>
        /// Makes a purchase for the specified product.
        /// </summary>
        /// <remarks>
        /// This method initiates the purchase flow for a product. The result contains information about the purchase status.
        /// Read more on the <see href="https://adapty.io/docs/unity-making-purchases">Adapty Documentation</see>
        /// </remarks>
        /// <param name="product">An <see cref="AdaptyPaywallProduct"/> object retrieved from the paywall.</param>
        /// <param name="completionHandler">The action that will be called with the result. The result contains an <see cref="AdaptyPurchaseResult"/> object.</param>
        public static void MakePurchase(
            AdaptyPaywallProduct product,
            Action<AdaptyPurchaseResult, AdaptyError> completionHandler
        ) => MakePurchase(product, null, completionHandler);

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
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void ReportTransaction(
            string transactionId,
            Action<AdaptyError> completionHandler
        ) => ReportTransaction(transactionId, null, null, completionHandler);

        /// <summary>
        /// Reports a transaction to Adapty in Observer mode, assigning it to a variation.
        /// </summary>
        /// <remarks>
        /// See <see cref="ReportTransaction(string, string, string, Action{AdaptyError})"/>.
        /// </remarks>
        /// <param name="transactionId">A string identifier of your purchased transaction. For iOS, use the identifier of the StoreKit transaction: <see href="https://developer.apple.com/documentation/storekit/skpaymenttransaction">SKPaymentTransaction</see> (StoreKit 1) or <see href="https://developer.apple.com/documentation/storekit/transaction">Transaction</see> (StoreKit 2). For Android, use the order ID from the purchase object (`purchase.getOrderId()`).</param>
        /// <param name="variationId">An optional string identifier of the variation. You can get it using the <see cref="AdaptyFlow.VariationId"/> property of <see cref="AdaptyFlow"/>.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void ReportTransaction(
            string transactionId,
            string variationId,
            Action<AdaptyError> completionHandler
        ) => ReportTransaction(transactionId, variationId, null, completionHandler);

        /// <summary>
        /// Updates external attribution data for the profile to track user acquisition sources.
        /// </summary>
        /// <remarks>
        /// This method allows you to send attribution data from external providers (e.g., AppsFlyer, Adjust, Branch) to Adapty.
        /// Read more on the <see href="https://adapty.io/docs/attribution-integration">Adapty Documentation</see>
        /// </remarks>
        /// <param name="attribution">A dictionary containing attribution (conversion) data from the attribution provider. This overload is the default path; the string one is for providers that hand the data over already serialized.</param>
        /// <param name="provider">The external attribution provider: one of the <see cref="AdaptyExternalAttributionProvider"/> instances, or one constructed for a provider the backend added later.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void UpdateExternalAttribution(
            IReadOnlyDictionary<string, object> attribution,
            AdaptyExternalAttributionProvider provider,
            Action<AdaptyError> completionHandler
        )
        {
            // The only overload that has to encode an argument before it can build the request,
            // and therefore the only one that can fail outside the transport's own guard - a
            // reference loop or a throwing getter in the provider's graph. Reported the way the
            // transport would have reported it rather than thrown at the caller.
            string json;
            try
            {
                json = AdaptyJson.Serialize(attribution);
            }
            catch (Exception exception)
            {
                AdaptyRequest.FailWrongParam(
                    "update_external_attribution_data",
                    exception.ToString(),
                    completionHandler
                );
                return;
            }

            UpdateExternalAttribution(json, provider, completionHandler);
        }

        /// <summary>
        /// Opens the paywall in a web view or browser.
        /// </summary>
        /// <param name="paywall">An <see cref="AdaptyFlowPaywall"/> object to open.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void OpenWebPaywall(
            AdaptyFlowPaywall paywall,
            Action<AdaptyError> completionHandler
        ) => OpenWebPaywall(paywall, AdaptyWebPresentation.ExternalBrowser, completionHandler);

        /// <summary>
        /// Opens the product purchase page in a web view or browser.
        /// </summary>
        /// <param name="product">An <see cref="AdaptyPaywallProduct"/> object to open.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void OpenWebPaywall(
            AdaptyPaywallProduct product,
            Action<AdaptyError> completionHandler
        ) => OpenWebPaywall(product, AdaptyWebPresentation.ExternalBrowser, completionHandler);
    }

    public static partial class AdaptyUI
    {
        /// <summary>
        /// Creates a flow view from an AdaptyFlow object.
        /// </summary>
        /// <remarks>
        /// Right after receiving an <see cref="AdaptyFlow"/>, you can create the corresponding <see cref="AdaptyUIFlowView"/> to present it afterwards.
        /// Read more at <see href="https://adapty.io/docs/unity-quickstart-paywalls">Adapty Documentation</see>
        /// </remarks>
        /// <param name="flow">An <see cref="AdaptyFlow"/> object for which you are trying to create a view.</param>
        /// <param name="preferredLocales">Locale identifiers in order of preference; empty for the flow's default localization. See <see cref="CreateFlowView(AdaptyFlow, IReadOnlyList{string}, AdaptyUICreateFlowViewParameters, Action{AdaptyUIFlowView, AdaptyError})"/>.</param>
        /// <param name="completionHandler">The action that will be called with the result. The result contains an <see cref="AdaptyUIFlowView"/> object.</param>
        public static void CreateFlowView(
            AdaptyFlow flow,
            IReadOnlyList<string> preferredLocales,
            Action<AdaptyUIFlowView, AdaptyError> completionHandler
        ) => CreateFlowView(flow, preferredLocales, null, completionHandler);

        /// <summary>
        /// Dismisses the flow view and releases it.
        /// </summary>
        /// <remarks>
        /// A released view cannot be presented again. To keep it for another presentation, use
        /// <see cref="DismissFlowView(AdaptyUIFlowView, bool, Action{AdaptyError})"/>.
        /// </remarks>
        /// <param name="view">An <see cref="AdaptyUIFlowView"/> object representing the view to dismiss.</param>
        /// <param name="completionHandler">The action that will be called with the result.</param>
        public static void DismissFlowView(
            AdaptyUIFlowView view,
            Action<AdaptyError> completionHandler
        ) => DismissFlowView(view, true, completionHandler);
    }
}
