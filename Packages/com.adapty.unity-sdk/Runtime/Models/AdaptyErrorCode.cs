using UnityEngine.Scripting;

namespace AdaptySDK
{
    /// <summary>
    /// The numeric code carried by <see cref="AdaptyError.Code"/>.
    /// </summary>
    /// <remarks>
    /// Almost every value is the native SDK's own, so a code always arrives whether or not this
    /// enum names it. Most of those are produced by one platform only, and each member says which;
    /// where both produce a number, both meanings are given, because they are not always the same
    /// one. Two are different: <see cref="WrongParam"/> and
    /// <see cref="DecodingFailed"/> are also raised by this SDK itself, on either platform, when a
    /// wrong argument is caught before sending or a reply cannot be read — the native side is
    /// never reached in the first case and has already answered in the second.
    /// </remarks>
    [Preserve]
    public enum AdaptyErrorCode
    {
        /// <summary>
        /// A failure the native SDK could not classify.
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// iOS only. The client is not allowed to make the request.
        /// </summary>
        ClientInvalid = 1,

        /// <summary>
        /// iOS only. The user cancelled the request. Not a failure to report to them.
        /// </summary>
        PaymentCancelled = 2,

        /// <summary>
        /// iOS only. The purchase identifier was invalid.
        /// </summary>
        PaymentInvalid = 3,

        /// <summary>
        /// iOS only. This device is not allowed to make the payment — parental controls, for
        /// example.
        /// </summary>
        PaymentNotAllowed = 4,

        /// <summary>
        /// The product is not available in the current storefront. On Android this is Google
        /// Play's <c>ITEM_UNAVAILABLE</c>, which the native SDK maps to this code by name rather
        /// than by the offset the other billing codes use.
        /// </summary>
        StoreProductNotAvailable = 5,

        /// <summary>
        /// iOS only. The user has not allowed access to cloud service information.
        /// </summary>
        CloudServicePermissionDenied = 6,

        /// <summary>
        /// iOS only. The device could not connect to the network.
        /// </summary>
        CloudServiceNetworkConnectionFailed = 7,

        /// <summary>
        /// iOS only. The user has revoked permission to use this cloud service.
        /// </summary>
        CloudServiceRevoked = 8,

        /// <summary>
        /// iOS only. The user needs to acknowledge Apple's privacy policy.
        /// </summary>
        PrivacyAcknowledgementRequired = 9,

        /// <summary>
        /// iOS only. The app is using <c>SKPayment.requestData</c> without the entitlement for it.
        /// </summary>
        UnauthorizedRequestData = 10,

        /// <summary>
        /// iOS only. The subscription offer identifier is not valid.
        /// </summary>
        InvalidOfferIdentifier = 11,

        /// <summary>
        /// iOS only. The cryptographic signature of a promotional offer is not valid.
        /// </summary>
        InvalidSignature = 12,

        /// <summary>
        /// iOS only. One or more parameters of <c>SKPaymentDiscount</c> is missing.
        /// </summary>
        MissingOfferParams = 13,

        /// <summary>
        /// iOS only. The price of the offer is not valid.
        /// </summary>
        InvalidOfferPrice = 14,

        /// <summary>
        /// Android only. The SDK was called before <see cref="Adapty.Activate(AdaptySDK.AdaptyConfiguration, System.Action{AdaptySDK.AdaptyError})"/>.
        /// </summary>
        AdaptyNotInitialized = 20,

        /// <summary>
        /// Android only. The product was not found in Google Play for this application.
        /// </summary>
        ProductNotFound = 22,

        /// <summary>
        /// Android only. The subscription being replaced was not found in the purchase history.
        /// </summary>
        CurrentSubscriptionToUpdateNotFoundInHistory = 24,

        /// <summary>
        /// Android only. Google Play's <c>SERVICE_TIMEOUT</c>: the billing service did not answer
        /// in time. Worth retrying.
        /// </summary>
        BillingServiceTimeout = 97,

        /// <summary>
        /// Android only. Google Play's <c>FEATURE_NOT_SUPPORTED</c>: the Play Store version on the
        /// device does not support what was asked for.
        /// </summary>
        FeatureNotSupported = 98,

        /// <summary>
        /// Android only. Google Play's <c>SERVICE_DISCONNECTED</c>: the connection to the billing
        /// service was lost. Worth retrying.
        /// </summary>
        BillingServiceDisconnected = 99,

        /// <summary>
        /// Android only. Google Play's <c>SERVICE_UNAVAILABLE</c>: the billing service is not
        /// reachable, usually a network problem. Worth retrying.
        /// </summary>
        BillingServiceUnavailable = 102,

        /// <summary>
        /// Android only. Google Play's <c>BILLING_UNAVAILABLE</c>: billing is unavailable for this
        /// user or this API version — an unsupported Play Store, or a user who cannot transact.
        /// </summary>
        BillingUnavailable = 103,

        /// <summary>
        /// Android only. Google Play's <c>DEVELOPER_ERROR</c>: the request was malformed. A
        /// configuration problem in the app or the Play Console, not something the user can act on.
        /// </summary>
        DeveloperError = 105,

        /// <summary>
        /// Android only. Google Play's <c>ERROR</c>, and the fallback for any billing response the
        /// native SDK does not name.
        /// </summary>
        BillingError = 106,

        /// <summary>
        /// Android only. Google Play's <c>ITEM_ALREADY_OWNED</c>: the user already owns this
        /// product. Restore rather than buy.
        /// </summary>
        ItemAlreadyOwned = 107,

        /// <summary>
        /// Android only. Google Play's <c>ITEM_NOT_OWNED</c>: the product being consumed or
        /// replaced is not owned by the user.
        /// </summary>
        ItemNotOwned = 108,

        /// <summary>
        /// Android only. Google Play's <c>NETWORK_ERROR</c>: the request to the billing service
        /// failed on the network. Worth retrying.
        /// </summary>
        BillingNetworkError = 112,

        /// <summary>
        /// No products were found for the placement. Usually a Dashboard or store configuration
        /// that has not propagated yet.
        /// </summary>
        NoProductIDsFound = 1000,

        /// <summary>
        /// iOS only. The App Store could not be asked for the products.
        /// </summary>
        ProductRequestFailed = 1002,

        /// <summary>
        /// iOS only. In-app purchases are not allowed on this device.
        /// </summary>
        CantMakePayments = 1003,

        /// <summary>
        /// Nothing to restore. No pinned native produces it any more: iOS never did, and the
        /// Android 4.1 native handles it internally — <see cref="Adapty.RestorePurchases(System.Action{AdaptySDK.AdaptyProfile, AdaptySDK.AdaptyError})"/> completes with the
        /// current profile instead. The member stays because the code is still the native SDKs'
        /// own and an older native, or a future one, may send it.
        /// </summary>
        NoPurchasesToRestore = 1004,

        /// <summary>
        /// iOS only. No valid App Store receipt was found on the device.
        /// </summary>
        CantReadReceipt = 1005,

        /// <summary>
        /// iOS only. The purchase failed in StoreKit.
        /// </summary>
        ProductPurchaseFailed = 1006,

        /// <summary>
        /// iOS only. Refreshing the App Store receipt failed.
        /// </summary>
        RefreshReceiptFailed = 1010,

        /// <summary>
        /// iOS only. The subscription status could not be fetched from the App Store.
        /// </summary>
        FetchSubscriptionStatusFailed = 1020,

        /// <summary>
        /// iOS only, and not reachable from Unity today. The native SDK raises it when StoreKit
        /// answers a purchase with <c>.pending</c> — Ask to Buy, or a payment method that settles
        /// later — from an overload that takes StoreKit's own result. The Unity bridge reports a
        /// transaction by its id, which is a different path with no pending state, so the code is
        /// named here for completeness rather than as something to handle. A pending purchase made
        /// through the SDK arrives as <see cref="AdaptyPurchaseResultType.Pending"/> instead.
        /// </summary>
        PaymentPendingError = 1050,

        /// <summary>
        /// iOS only. The product cannot be bought on the billing plan it was offered on, because
        /// StoreKit no longer offers that plan for it. Below iOS 26.4, or in an app built with
        /// Xcode older than 26.5, products are offered on their up-front terms instead, so this
        /// does not come up there.
        /// </summary>
        BillingPlanUnavailable = 1060,

        /// <summary>
        /// The two platforms mean different things by this number. On iOS the SDK was called
        /// before <see cref="Adapty.Activate(AdaptySDK.AdaptyConfiguration, System.Action{AdaptySDK.AdaptyError})"/>; on Android the Adapty backend answered 401 or 403,
        /// which points at the API key.
        /// </summary>
        NotActivated = 2002,

        /// <summary>
        /// The Adapty backend answered with a 4xx other than 401 and 403.
        /// </summary>
        BadRequest = 2003,

        /// <summary>
        /// The Adapty backend answered 429, 499 or a 5xx. Worth retrying.
        /// </summary>
        ServerError = 2004,

        /// <summary>
        /// The request to the Adapty backend failed on the network.
        /// </summary>
        NetworkFailed = 2005,

        /// <summary>
        /// A response could not be decoded. If it arrives from a call this SDK makes, the versions
        /// of the Unity and native SDKs may not match.
        /// </summary>
        /// <remarks>
        /// Raised by this SDK on either platform, as well as by the native ones.
        /// </remarks>
        DecodingFailed = 2006,

        /// <summary>
        /// The parameters of a request could not be encoded.
        /// </summary>
        /// <remarks>
        /// Declared by the native iOS SDK for its own encoding failures. This SDK does not raise
        /// it: a request it cannot encode is reported as <see cref="WrongParam"/> — the code the
        /// native side answers a wrong argument with.
        /// </remarks>
        EncodingFailed = 2009,

        /// <summary>
        /// The call needs analytics, which the profile has switched off.
        /// </summary>
        AnalyticsDisabled = 3000,

        /// <summary>
        /// A parameter of the call was not valid.
        /// </summary>
        /// <remarks>
        /// Also raised by this SDK itself, on either platform, when it can see the argument is
        /// wrong before sending — a null the request cannot carry, or a value the serializer
        /// cannot write. The call never leaves the SDK in that case.
        /// </remarks>
        WrongParam = 3001,

        /// <summary>
        /// iOS only. <see cref="Adapty.Activate(AdaptySDK.AdaptyConfiguration, System.Action{AdaptySDK.AdaptyError})"/> was called more than once.
        /// </summary>
        ActivateOnceError = 3005,

        /// <summary>
        /// The profile changed while the operation was running — an <see cref="Adapty.Identify(System.String, System.Action{AdaptySDK.AdaptyError})"/>
        /// or <see cref="Adapty.Logout(System.Action{AdaptySDK.AdaptyError})"/> in between. Repeat the operation on the new profile.
        /// </summary>
        ProfileWasChanged = 3006,

        /// <summary>
        /// iOS only. The data handed to the SDK is of a shape it does not support.
        /// </summary>
        UnsupportedData = 3007,

        /// <summary>
        /// <see cref="Adapty.Logout(System.Action{AdaptySDK.AdaptyError})"/> was called for a profile that was never identified.
        /// </summary>
        UnidentifiedUserLogout = 3020,

        /// <summary>
        /// iOS only. The fetch did not finish within the timeout the call was given.
        /// </summary>
        FetchTimeoutError = 3101,

        /// <summary>
        /// iOS only. <see cref="Adapty.ShowStoreMessages(System.Collections.Generic.IReadOnlyList{AdaptyStoreMessageType}, System.Action{AdaptyError})"/>
        /// was called while the messages of an earlier call were still being shown.
        /// </summary>
        OperationInProgress = 3201,

        /// <summary>
        /// iOS only. <see cref="Adapty.ShowStoreMessages(System.Collections.Generic.IReadOnlyList{AdaptyStoreMessageType}, System.Action{AdaptyError})"/>
        /// found no active window scene to show the messages in.
        /// </summary>
        ResolverFailure = 3202,

        /// <summary>
        /// iOS only. Flows need iOS 16 or later: below it a flow view cannot be created, presented
        /// or sent a message.
        /// </summary>
        PlatformNotSupported = 4001,

        /// <summary>
        /// iOS only. A flow or onboarding call was made before
        /// <see cref="Adapty.Activate(AdaptySDK.AdaptyConfiguration, System.Action{AdaptySDK.AdaptyError})"/> completed.
        /// </summary>
        AdaptyNotActivated = 4002,

        /// <summary>
        /// iOS only. A flow or onboarding call was made before the SDK's UI part was activated,
        /// which happens during <see cref="Adapty.Activate(AdaptySDK.AdaptyConfiguration, System.Action{AdaptySDK.AdaptyError})"/>.
        /// </summary>
        AdaptyUINotActivated = 4003,

        /// <summary>
        /// iOS only. The SDK's UI part was activated more than once.
        /// </summary>
        AdaptyUIActivateOnce = 4005,

        /// <summary>
        /// iOS only. Reported through <c>FlowViewDidReceiveError</c> when an element in the flow is
        /// not of the type the layout expects.
        /// </summary>
        WrongComponentType = 4103,

        /// <summary>
        /// Reported through <c>FlowViewDidReceiveError</c> when an asset in the flow is not of the
        /// type the layout expects.
        /// </summary>
        WrongAssetType = 4104,

        /// <summary>
        /// Reported through <c>FlowViewDidReceiveError</c> when the flow's script raised an
        /// exception.
        /// </summary>
        JsException = 4105,

        /// <summary>
        /// Reported through <c>FlowViewDidReceiveError</c> when the flow asked to navigate
        /// somewhere the renderer has no navigator for.
        /// </summary>
        NavigatorNotFound = 4106,

        /// <summary>
        /// Reported through <c>FlowViewDidReceiveError</c> when an action in the flow carries a URL
        /// that cannot be opened.
        /// </summary>
        InvalidActionUrl = 4107,

        /// <summary>
        /// iOS only. Reported through <c>FlowViewDidReceiveError</c> when an action in the flow
        /// carries a URL whose scheme the SDK does not open.
        /// </summary>
        UnsupportedUrlScheme = 4108,

        /// <summary>
        /// iOS only. The web view of an onboarding failed to load it.
        /// </summary>
        WebKit = 4200,

        /// <summary>
        /// iOS only. The operation was interrupted before it could finish.
        /// </summary>
        OperationInterrupted = 9000,
    }
}
