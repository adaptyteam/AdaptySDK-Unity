using UnityEngine;

/// <summary>
/// Hands the native SDKs the resolver for the flow's custom elements. The resolver is native code
/// (Assets/Plugins/iOS/AdaptyDemoCustomElements.swift, Assets/Plugins/Android/DemoCustomElements.java);
/// it is set once, at launch, before any flow is created.
/// </summary>
public static class DemoCustomElements
{
#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void AdaptyDemoSetCustomElementsResolver();
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
#if UNITY_IOS && !UNITY_EDITOR
        AdaptyDemoSetCustomElementsResolver();
#elif UNITY_ANDROID && !UNITY_EDITOR
        using (var resolver = new AndroidJavaClass("com.adapty.demo.DemoCustomElements"))
        {
            resolver.CallStatic("register");
        }
#endif
    }
}
