#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEngine;

public static class Depo4AndroidBuildSetup
{
    private const string PackageId = "com.neonsiege.depo4";
    private const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Depo4/Configure Android + Build AAB")]
    public static void ConfigureAndBuild()
    {
        if (!File.Exists(ScenePath))
        {
            EditorUtility.DisplayDialog("Depo4", "Main scene was not found: " + ScenePath, "OK");
            return;
        }

        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        EditorUserBuildSettings.buildAppBundle = true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
        PlayerSettings.productName = "Depo4 Zombie Siege";
        PlayerSettings.companyName = "Depo4 Studio";
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);

        string outputDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Builds");
        Directory.CreateDirectory(outputDirectory);
        string outputPath = Path.Combine(outputDirectory, "Depo4-" + PlayerSettings.bundleVersion + ".aab");
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
            EditorUtility.DisplayDialog("Depo4", "AAB build completed:\n" + outputPath, "OK");
        else
            EditorUtility.DisplayDialog("Depo4", "AAB build failed. Check the Unity Console for details.", "OK");
    }

    private static Android最低SdkVersion Android最低SdkVersion()
    {
        return Android最低SdkVersion.AndroidApiLevel26;
    }
}
#endif
