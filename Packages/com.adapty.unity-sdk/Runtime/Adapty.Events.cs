using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using UnityEngine;
using AdaptySDK.Serialization;
using Newtonsoft.Json.Linq;
#if UNITY_IOS && !UNITY_EDITOR
using _AdaptyCallbackAction = AdaptySDK.iOS.AdaptyIOSCallbackAction;
#elif UNITY_ANDROID && !UNITY_EDITOR
using _AdaptyCallbackAction = AdaptySDK.Android.AdaptyAndroid;
#else
using _AdaptyCallbackAction = AdaptySDK.Noop.AdaptyNoopCallbackAction;
#endif

namespace AdaptySDK
{
    public static partial class Adapty
    {
        private static IAdaptyEventListener m_Listener;
        private static IAdaptyFlowsEventsListener m_FlowsEventsListener;
        private static IAdaptyUISystemRequestsHandler m_SystemRequestsHandler;
        private static IAdaptyUIObserverModeResolver m_ObserverModeResolver;

        // Not cleared by a reset: like the bridge registration, this is infrastructure derived from
        // the environment, identical every run, and InitializeTransport re-captures it on each one.
        private static SynchronizationContext m_MainThreadContext;
        private static int m_MainThreadId = -1;

        /// <summary>
        /// With Domain Reload disabled, statics survive leaving Play Mode, so the listeners a
        /// previous run registered would still be here - and would receive the next run's events.
        /// Unity calls this before the first scene of every run.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetListeners()
        {
            m_Listener = null;
            m_FlowsEventsListener = null;
            m_SystemRequestsHandler = null;
            m_ObserverModeResolver = null;
        }

        /// <summary>
        /// Registers the platform callback transport, before the first scene loads.
        /// </summary>
        /// <remarks>
        /// Nothing native reaches C# until this has run: on iOS the bridge drops a completion while
        /// its delegate is null, and on Android the helper is not initialised. It used to happen
        /// inside the listener setters, which made every completion handler depend on a
        /// subscription that is optional and unrelated. The stage covers the whole MonoBehaviour
        /// lifecycle and runs on the scripting thread, whose looper Android's bridge registers on.
        /// The context captured here serves only <see cref="RunOnMainThread"/>.
        /// </remarks>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void InitializeTransport()
        {
            // Captured beside the registration because it serves the same boundary, and the stage
            // guarantees Unity's context is the current one here.
            m_MainThreadContext = SynchronizationContext.Current;
            m_MainThreadId = Thread.CurrentThread.ManagedThreadId;

            _AdaptyCallbackAction.InitializeOnce();
        }

        /// <summary>
        /// Runs the action on the main thread: inline when the caller is already there, posted
        /// otherwise - through the captured <see cref="SynchronizationContext"/>, and on Android
        /// through the thread's native looper.
        /// </summary>
        /// <remarks>
        /// For the requests behind the delegates the SDK hands to app code - the permission
        /// <c>respond</c> and the observer-mode reports - which the app may invoke from any thread.
        /// On Android the bridge is JNI, and a thread Unity did not attach cannot enter it, so the
        /// hop is what makes "any thread" true off the main one. Both requests answer a flow that is
        /// on screen, and on Android Unity's player loop is paused under it: a context post would
        /// wait for the flow to close, the looper does not (see <c>AdaptyAndroidLooper</c>). Without
        /// a captured context the action runs inline, which is where every call was made before the
        /// capture existed.
        /// </remarks>
        internal static void RunOnMainThread(Action action)
        {
            var context = m_MainThreadContext;
            if (context is null || Thread.CurrentThread.ManagedThreadId == m_MainThreadId)
            {
                action();
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            AdaptySDK.Android.AdaptyAndroidLooper.Post(action);
#else
            context.Post(_ => action(), null);
#endif
        }

        /// <summary>
        /// Sets the event listener for Adapty SDK events.
        /// </summary>
        /// <param name="listener">The <see cref="IAdaptyEventListener"/> implementation to receive events, or null to detach the previous one.</param>
        public static void SetEventListener(IAdaptyEventListener listener)
        {
            m_Listener = listener;
        }

        /// <summary>
        /// Sets the event listener for flow view events.
        /// </summary>
        /// <param name="listener">The <see cref="IAdaptyFlowsEventsListener"/> implementation to receive events, or null to detach the previous one.</param>
        public static void SetFlowsEventsListener(IAdaptyFlowsEventsListener listener)
        {
            m_FlowsEventsListener = listener;
        }

        /// <summary>
        /// Sets the handler for system requests initiated by a flow (OS permission prompts and store review requests).
        /// </summary>
        /// <param name="handler">The <see cref="IAdaptyUISystemRequestsHandler"/> implementation to receive requests, or null to detach the previous one.</param>
        public static void SetSystemRequestsHandler(IAdaptyUISystemRequestsHandler handler)
        {
            m_SystemRequestsHandler = handler;
        }

        /// <summary>
        /// Sets the resolver for purchases and restores initiated by a flow while the SDK runs in Observer mode.
        /// </summary>
        /// <param name="resolver">The <see cref="IAdaptyUIObserverModeResolver"/> implementation to resolve purchases and restores, or null to detach the previous one.</param>
        public static void SetObserverModeResolver(IAdaptyUIObserverModeResolver resolver)
        {
            m_ObserverModeResolver = resolver;
        }

        private static bool RequireEventListener(string eventId)
        {
            if (m_Listener == null)
            {
                Debug.LogWarning(
                    string.Format(
                        "[Adapty] Event listener is not set, ignoring event '{0}'. Call Adapty.SetEventListener() to receive events.",
                        eventId
                    )
                );
                return false;
            }
            return true;
        }

        private static bool RequireFlowsListener(string eventId)
        {
            if (m_FlowsEventsListener == null)
            {
                Debug.LogWarning(
                    string.Format(
                        "[Adapty] Flows events listener is not set, ignoring event '{0}'. Call Adapty.SetFlowsEventsListener() to receive flow events.",
                        eventId
                    )
                );
                return false;
            }
            return true;
        }

        /// <summary>
        /// Entry point for every event the native side pushes.
        /// </summary>
        /// <remarks>
        /// Nothing is allowed to escape. The call arrives from native code - on iOS through a
        /// reverse-P/Invoke callback with no handler behind it - so an exception here does not
        /// surface as a C# error, it takes the process down on IL2CPP. A malformed payload or a
        /// throwing listener is logged and the event is dropped.
        /// </remarks>
        internal static void OnMessage(string id, string json)
        {
            if (string.IsNullOrEmpty(json))
                return;

            try
            {
                if (AdaptyJson.ParseDocument(json) is not JObject parameters)
                {
                    return;
                }

                Dispatch(id, parameters);
            }
            catch (Exception e)
            {
                Debug.LogError(
                    string.Format("[Adapty] Event '{0}' failed: {1}", id ?? "(null)", e)
                );
            }
        }

        private static T Required<T>(JObject parameters, string key) =>
            AdaptyJsonRequire.Token(parameters, key).ToObject<T>(AdaptyJson.CreateSerializerFor(typeof(T)));

        private static T Optional<T>(JObject parameters, string key)
        {
            var value = parameters[key];
            return value is null || value.Type == JTokenType.Null
                ? default(T)
                : value.ToObject<T>(AdaptyJson.CreateSerializerFor(typeof(T)));
        }

        /// <summary>
        /// Asks the custom resolver a <c>flow_view_did_ask_localization</c> names, and returns what
        /// it chose. Null leaves the choice to the fallback resolver.
        /// </summary>
        /// <remarks>
        /// The event carries no view: it arrives while the view is still being built, so it is not
        /// a listener's business and needs no listener to be set. An id the flow does not have is
        /// passed on as it is - the native side ignores it and falls back - with a warning, since
        /// that is a bug in the resolver.
        /// </remarks>
        private static string ResolveLocalization(JObject parameters)
        {
            var resolverId = Required<string>(parameters, "resolver_id");
            var resolver = AdaptyUILocalizationResolvers.Find(resolverId);
            if (resolver is null)
            {
                return null;
            }

            var preferredLocales = Required<List<string>>(parameters, "preferred_locales");
            var locales = Required<List<string>>(parameters, "locales");
            var source = new AdaptyUILocalizationSource(
                locales,
                Optional<string>(parameters, "default_locale")
            );

            string result = null;
            AdaptyCallbacks.InvokeSafe(
                () => result = resolver(new ReadOnlyCollection<string>(preferredLocales), source),
                "Failed to invoke AdaptyUICustomLocalizationResolver"
            );

            if (result != null && result != source.DefaultLocale && !locales.Contains(result))
            {
                Debug.LogWarning(
                    string.Format(
                        "[Adapty] The custom localization resolver returned '{0}', which the flow does not have; the fallback resolver chooses instead. Return one of {1}, spelled exactly the same, or null.",
                        result,
                        source
                    )
                );
            }

            return result;
        }

        private static void Dispatch(string id, JObject parameters)
        {
            switch (id)
            {
                case "did_load_latest_profile":
                    {
                        if (!RequireEventListener(id))
                            return;
                        var profile = Required<AdaptyProfile>(parameters, "profile");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_Listener.OnLoadLatestProfile(profile),
                            "Failed to invoke IAdaptyEventListener.OnLoadLatestProfile(..)"
                        );
                        return;
                    }
                case "did_receive_promoted_purchase":
                    {
                        if (!RequireEventListener(id))
                            return;
                        var product = Required<AdaptyPromotedProduct>(parameters, "product");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_Listener.OnReceivePromotedPurchase(product),
                            "Failed to invoke IAdaptyEventListener.OnReceivePromotedPurchase(..)"
                        );
                        return;
                    }
                case "on_installation_details_success":
                    {
                        if (!RequireEventListener(id))
                            return;
                        var details = Required<AdaptyInstallationDetails>(parameters, "details");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_Listener.OnInstallationDetailsSuccess(details),
                            "Failed to invoke IAdaptyEventListener.OnInstallationDetailsSuccess(..)"
                        );
                        return;
                    }
                case "on_installation_details_fail":
                    {
                        if (!RequireEventListener(id))
                            return;
                        var error = Required<AdaptyError>(parameters, "error");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_Listener.OnInstallationDetailsFail(error),
                            "Failed to invoke IAdaptyEventListener.OnInstallationDetailsFail(..)"
                        );
                        return;
                    }
                case "onboarding_did_fail_with_error":
                case "onboarding_on_analytics_action":
                case "onboarding_did_finish_loading":
                case "onboarding_on_close_action":
                case "onboarding_on_paywall_action":
                case "onboarding_on_custom_action":
                case "onboarding_on_state_updated_action":
                    OnLegacyOnboardingMessage(id, parameters);
                    return;
                case "flow_view_did_appear":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_FlowsEventsListener.FlowViewDidAppear(view),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidAppear(..)"
                        );
                        return;
                    }
                case "flow_view_did_disappear":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_FlowsEventsListener.FlowViewDidDisappear(view),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidDisappear(..)"
                        );
                        return;
                    }
                case "flow_view_did_perform_action":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var action = Required<AdaptyUIUserAction>(parameters, "action");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_FlowsEventsListener.FlowViewDidPerformAction(view, action),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidPerformAction(..)"
                        );
                        return;
                    }
                case "flow_view_did_select_product":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var productId = Required<string>(parameters, "product_id");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_FlowsEventsListener.FlowViewDidSelectProduct(view, productId),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidSelectProduct(..)"
                        );
                        return;
                    }
                case "flow_view_did_start_purchase":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var product = Required<AdaptyPaywallProduct>(parameters, "product");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_FlowsEventsListener.FlowViewDidStartPurchase(view, product),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidStartPurchase(..)"
                        );
                        return;
                    }
                case "flow_view_did_finish_purchase":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var product = Required<AdaptyPaywallProduct>(parameters, "product");
                        var purchaseResult = Required<AdaptyPurchaseResult>(parameters, "purchased_result");
                        AdaptyCallbacks.InvokeSafe(
                            () =>
                                m_FlowsEventsListener.FlowViewDidFinishPurchase(
                                    view,
                                    product,
                                    purchaseResult
                                ),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidFinishPurchase(..)"
                        );
                        return;
                    }
                case "flow_view_did_fail_purchase":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var product = Required<AdaptyPaywallProduct>(parameters, "product");
                        var error = Required<AdaptyError>(parameters, "error");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_FlowsEventsListener.FlowViewDidFailPurchase(view, product, error),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidFailPurchase(..)"
                        );
                        return;
                    }
                case "flow_view_did_start_restore":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_FlowsEventsListener.FlowViewDidStartRestore(view),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidStartRestore(..)"
                        );
                        return;
                    }
                case "flow_view_did_finish_restore":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var profile = Required<AdaptyProfile>(parameters, "profile");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_FlowsEventsListener.FlowViewDidFinishRestore(view, profile),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidFinishRestore(..)"
                        );
                        return;
                    }
                case "flow_view_did_fail_restore":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var error = Required<AdaptyError>(parameters, "error");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_FlowsEventsListener.FlowViewDidFailRestore(view, error),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidFailRestore(..)"
                        );
                        return;
                    }
                case "flow_view_did_receive_error":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var error = Required<AdaptyError>(parameters, "error");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_FlowsEventsListener.FlowViewDidReceiveError(view, error),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidReceiveError(..)"
                        );
                        return;
                    }
                case "flow_view_did_fail_loading_products":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var error = Required<AdaptyError>(parameters, "error");
                        AdaptyCallbacks.InvokeSafe(
                            () => m_FlowsEventsListener.FlowViewDidFailLoadingProducts(view, error),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidFailLoadingProducts(..)"
                        );
                        return;
                    }
                case "flow_view_did_finish_web_payment_navigation":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var product = Optional<AdaptyPaywallProduct>(parameters, "product");
                        var error = Optional<AdaptyError>(parameters, "error");
                        AdaptyCallbacks.InvokeSafe(
                            () =>
                                m_FlowsEventsListener.FlowViewDidFinishWebPaymentNavigation(
                                    view,
                                    product,
                                    error
                                ),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidFinishWebPaymentNavigation(..)"
                        );
                        return;
                    }
                case "flow_view_did_receive_analytic_event":
                    {
                        if (!RequireFlowsListener(id))
                            return;
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var name = Required<string>(parameters, "name");
                        var analyticParameters = Required<Dictionary<string, object>>(parameters, "params");
                        AdaptyCallbacks.InvokeSafe(
                            () =>
                                m_FlowsEventsListener.FlowViewDidReceiveAnalyticEvent(
                                    view,
                                    name,
                                    new ReadOnlyDictionary<string, object>(analyticParameters)
                                ),
                            "Failed to invoke IAdaptyFlowsEventsListener.FlowViewDidReceiveAnalyticEvent(..)"
                        );
                        return;
                    }
                case "flow_view_did_ask_localization":
                    {
                        // Without its id an ask cannot be answered: the native side lets it time
                        // out. With one, it is answered whatever happens below - with no result
                        // when the resolver is unknown, says nothing, or throws - so view creation
                        // never waits for the timeout on the SDK's account.
                        var eventId = Required<string>(parameters, "event_id");
                        string result = null;
                        try
                        {
                            result = ResolveLocalization(parameters);
                        }
                        finally
                        {
                            AdaptyUI.FlowViewAnswerLocalization(eventId, result);
                        }
                        return;
                    }
                case "flow_view_did_ask_permission":
                    {
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var eventId = Required<string>(parameters, "event_id");
                        var permission = Required<string>(parameters, "permission");

                        var customArgs = Optional<Dictionary<string, string>>(
                            parameters,
                            "custom_args"
                        );

                        if (m_SystemRequestsHandler == null)
                        {
                            // Send no answer: the native HostRequestRegistry keeps the request pending
                            // until the view tears down, then resolves it as denied there. Fabricating an
                            // answer here would duplicate that fallback across two layers — this matches
                            // both the native no-handler behavior and the Flutter SDK.
                            Debug.LogWarning(
                                string.Format(
                                    "[Adapty] System requests handler is not set, ignoring permission request '{0}'. Call Adapty.SetSystemRequestsHandler() to handle permission requests.",
                                    permission
                                )
                            );
                            return;
                        }

                        // respond(..) is typically invoked from an OS permission callback, off the main thread.
                        var answered = 0;
                        Action<bool, string> respond = (granted, detail) =>
                        {
                            if (Interlocked.Exchange(ref answered, 1) == 1)
                            {
                                Debug.LogWarning(
                                    "[Adapty] Permission request has already been answered, ignoring subsequent respond(..) call."
                                );
                                return;
                            }
                            AdaptyUI.FlowViewAnswerPermission(eventId, granted, detail);
                        };

                        AdaptyCallbacks.InvokeSafe(
                            () =>
                                m_SystemRequestsHandler.FlowViewDidAskPermission(
                                    view,
                                    permission,
                                    customArgs is null
                                        ? null
                                        : new ReadOnlyDictionary<string, string>(customArgs),
                                    respond
                                ),
                            "Failed to invoke IAdaptyUISystemRequestsHandler.FlowViewDidAskPermission(..)"
                        );
                        return;
                    }
                case "flow_view_did_request_app_review":
                    {
                        var view = Required<AdaptyUIFlowView>(parameters, "view");

                        if (m_SystemRequestsHandler == null)
                        {
                            AdaptyUI.RequestAppReview(null);
                            return;
                        }

                        AdaptyCallbacks.InvokeSafe(
                            () => m_SystemRequestsHandler.FlowViewDidRequestAppReview(view),
                            "Failed to invoke IAdaptyUISystemRequestsHandler.FlowViewDidRequestAppReview(..)"
                        );
                        return;
                    }
                case "flow_view_observer_did_initiate_purchase":
                    {
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var eventId = Required<string>(parameters, "event_id");
                        var product = Required<AdaptyPaywallProduct>(parameters, "product");

                        if (m_ObserverModeResolver == null)
                        {
                            Debug.LogWarning(
                                "[Adapty] Observer mode resolver is not set, ignoring initiated purchase. Call Adapty.SetObserverModeResolver() to handle purchases in Observer mode."
                            );
                            return;
                        }

                        Action onStartPurchase = () =>
                            AdaptyUI.SendObserverEvent("observer_purchase_did_start", eventId);
                        Action onFinishPurchase = () =>
                            AdaptyUI.SendObserverEvent("observer_purchase_did_finish", eventId);

                        AdaptyCallbacks.InvokeSafe(
                            () =>
                                m_ObserverModeResolver.FlowViewDidInitiatePurchase(
                                    view,
                                    product,
                                    onStartPurchase,
                                    onFinishPurchase
                                ),
                            "Failed to invoke IAdaptyUIObserverModeResolver.FlowViewDidInitiatePurchase(..)"
                        );
                        return;
                    }
                case "flow_view_observer_did_initiate_restore":
                    {
                        var view = Required<AdaptyUIFlowView>(parameters, "view");
                        var eventId = Required<string>(parameters, "event_id");

                        if (m_ObserverModeResolver == null)
                        {
                            Debug.LogWarning(
                                "[Adapty] Observer mode resolver is not set, ignoring initiated restore. Call Adapty.SetObserverModeResolver() to handle restores in Observer mode."
                            );
                            return;
                        }

                        Action onStartRestore = () =>
                            AdaptyUI.SendObserverEvent("observer_restore_did_start", eventId);
                        Action onFinishRestore = () =>
                            AdaptyUI.SendObserverEvent("observer_restore_did_finish", eventId);

                        AdaptyCallbacks.InvokeSafe(
                            () =>
                                m_ObserverModeResolver.FlowViewDidInitiateRestore(
                                    view,
                                    onStartRestore,
                                    onFinishRestore
                                ),
                            "Failed to invoke IAdaptyUIObserverModeResolver.FlowViewDidInitiateRestore(..)"
                        );
                        return;
                    }
                default:
                    Debug.LogWarning(
                        string.Format("[Adapty] Unknown event id '{0}', ignoring.", id ?? "(null)")
                    );
                    return;
            }
        }
    }
}
