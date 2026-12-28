#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using UnityEngine;

public static class Depo4AndroidBuildSetup
{
    private const string PackageId = "com.neonsprint.threed";
    private const string ScenePath = "Assets/Scenes/Main.unity";

    [MenuItem("Subway Dash/Configure Android + Build AAB")]
    public static void ConfigureAndBuild()
    {
        if (!File.Exists(ScenePath))
        {
            EditorUtility.DisplayDialog("Subway Dash 3D", "Main scene was not found: " + ScenePath, "OK");
            return;
        }

        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        EditorUserBuildSettings.buildAppBundle = true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
        PlayerSettings.productName = "Subway Dash 3D";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.companyName = "Subway Dash Studio";
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);

        // Version is committed in ProjectSettings; do not increment during export.

        string outputDirectory = Path.Combine(Directory.GetCurrentDirectory(), "Builds");
        Directory.CreateDirectory(outputDirectory);
        string outputPath = Path.Combine(outputDirectory, "SubwayDash3D-" + PlayerSettings.bundleVersion + ".aab");
        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
            EditorUtility.DisplayDialog("Subway Dash 3D", "AAB build completed:\n" + outputPath, "OK");
        else
            EditorUtility.DisplayDialog("Subway Dash 3D", "AAB build failed. Check the Unity Console for details.", "OK");
    }

    private static void IncrementReleaseVersions()
    {
        int currentCode = PlayerSettings.Android.bundleVersionCode;
        int nextCode = checked(currentCode + 1);
        PlayerSettings.Android.bundleVersionCode = nextCode;

        string[] parts = (PlayerSettings.bundleVersion ?? string.Empty).Split('.');
        int major;
        int minor;
        int patch = 0;

        if (parts.Length >= 2 &&
            int.TryParse(parts[0], out major) &&
            int.TryParse(parts[1], out minor))
        {
            if (parts.Length >= 3)
                int.TryParse(parts[2], out patch);

            PlayerSettings.bundleVersion = major + "." + minor + "." + checked(patch + 1);
        }
        else
        {
            PlayerSettings.bundleVersion = "1.1.1";
        }

        Debug.Log("[Subway Dash 3D] Release version advanced to " +
                  PlayerSettings.bundleVersion + " (versionCode " + nextCode + ").");
    }
}
#endif
