using System;
using System.IO;
using AdaptyCi;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// The player build GameCI runs on every Unity version the package supports.
/// </summary>
/// <remarks>
/// unity-builder calls this through <c>buildMethod</c> with <c>-buildTarget</c> and
/// <c>-customBuildPath</c>. The project keeps no ProjectSettings of its own, because each editor
/// version under test writes its own defaults, so everything the build depends on is set here:
/// IL2CPP and managed stripping High, as an app ships; iOS 15.0, the SDK's floor, which
/// AdaptyIOSBuildValidator enforces; the simulator SDK on iOS, since the Xcode project is compiled
/// for the simulator without signing; ARM64 on Android.
/// </remarks>
public static class ConsumerBuild
{
    private const string BundleId = "com.adapty.ci.consumer";
    private const string ScenePath = "Assets/Generated/Consumer.unity";

    public static void Build()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        var named = NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(target));
        var output = Argument("-customBuildPath");

        PlayerSettings.SetApplicationIdentifier(named, BundleId);
        PlayerSettings.SetScriptingBackend(named, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetManagedStrippingLevel(named, ManagedStrippingLevel.High);

        switch (target)
        {
            case BuildTarget.iOS:
                PlayerSettings.iOS.targetOSVersionString = "15.0";
                PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
                break;
            case BuildTarget.Android:
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                break;
            default:
                Fail($"Unsupported build target {target}.");
                return;
        }

        var report = BuildPipeline.BuildPlayer(
            new BuildPlayerOptions
            {
                scenes = new[] { CreateScene() },
                target = target,
                locationPathName = output,
                options = BuildOptions.None,
            }
        );

        if (report.summary.result != BuildResult.Succeeded)
            Fail($"Build {report.summary.result} with {report.summary.totalErrors} error(s).");

        EditorApplication.Exit(0);
    }

    // One scene holding the smoke component, written at build time so the repository carries no
    // scene YAML tied to one editor version's serialization.
    private static string CreateScene()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        new GameObject("Adapty").AddComponent<ConsumerSmoke>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        return ScenePath;
    }

    private static string Argument(string name)
    {
        var args = Environment.GetCommandLineArgs();
        var index = Array.IndexOf(args, name);
        if (index < 0 || index + 1 >= args.Length)
            Fail($"Missing {name}.");
        return args[index + 1];
    }

    private static void Fail(string message)
    {
        Debug.LogError($"[ConsumerBuild] {message}");
        EditorApplication.Exit(1);
    }
}
