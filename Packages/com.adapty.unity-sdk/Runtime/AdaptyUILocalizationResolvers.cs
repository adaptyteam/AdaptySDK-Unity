using System;
using System.Collections.Generic;
using UnityEngine;

namespace AdaptySDK
{
    /// <summary>
    /// The custom localization resolvers of the flow views being built, keyed by the
    /// <c>custom_id</c> their create request carried.
    /// </summary>
    /// <remarks>
    /// The native SDK asks a resolver only while <c>adapty_ui_create_flow_view</c> is in flight, so
    /// <c>AdaptyUI.CreateFlowView</c> registers one just before sending and removes it in the
    /// completion, on success and on failure alike. An ask for an id that is not here - unknown,
    /// or already removed - is answered without a result, and the fallback resolver chooses.
    /// </remarks>
    internal static class AdaptyUILocalizationResolvers
    {
        private static readonly object s_Lock = new object();
        private static readonly Dictionary<string, AdaptyUICustomLocalizationResolver> s_Resolvers =
            new Dictionary<string, AdaptyUICustomLocalizationResolver>();

        /// <summary>
        /// These are the app's delegates, held on its behalf, so a previous Play Mode run's must not
        /// answer the next run's asks when Domain Reload is disabled.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetLocalizationResolvers()
        {
            lock (s_Lock)
            {
                s_Resolvers.Clear();
            }
        }

        internal static string Register(AdaptyUICustomLocalizationResolver resolver)
        {
            var id = Guid.NewGuid().ToString("N");
            lock (s_Lock)
            {
                s_Resolvers[id] = resolver;
            }
            return id;
        }

        internal static void Unregister(string id)
        {
            lock (s_Lock)
            {
                s_Resolvers.Remove(id);
            }
        }

        internal static AdaptyUICustomLocalizationResolver Find(string id)
        {
            if (id is null)
            {
                return null;
            }

            lock (s_Lock)
            {
                return s_Resolvers.TryGetValue(id, out var resolver) ? resolver : null;
            }
        }

        internal static int Count
        {
            get
            {
                lock (s_Lock)
                {
                    return s_Resolvers.Count;
                }
            }
        }
    }
}
