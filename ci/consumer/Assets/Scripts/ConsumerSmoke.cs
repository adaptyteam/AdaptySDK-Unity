using AdaptySDK;
using UnityEngine;

namespace AdaptyCi
{
    /// <summary>
    /// What an app does on its first screen: activate, read the profile, fetch and show a flow.
    /// </summary>
    /// <remarks>
    /// Nothing runs this in CI. It is here so the player build compiles and links the SDK the way an
    /// app uses it: with managed stripping at High, the linker keeps only what a scene reaches, and
    /// an SDK nothing references would be stripped down to nothing and prove nothing.
    /// </remarks>
    public sealed class ConsumerSmoke : MonoBehaviour
    {
        public string ApiKey = "public_live_ci";
        public string PlacementId = "ci";

        private void Start()
        {
            Adapty.Activate(
                new AdaptyConfiguration.Builder(ApiKey),
                error =>
                {
                    if (error != null)
                    {
                        Debug.LogError(error);
                        return;
                    }

                    Adapty.GetProfile((profile, profileError) => Debug.Log(profile?.ProfileId));
                    Adapty.GetFlow(PlacementId, (flow, flowError) =>
                    {
                        if (flow == null)
                            return;

                        AdaptyUI.CreateFlowView(flow, (view, viewError) =>
                        {
                            if (view != null)
                                AdaptyUI.PresentFlowView(view, presentError => { });
                        });
                    });
                }
            );
        }
    }
}
