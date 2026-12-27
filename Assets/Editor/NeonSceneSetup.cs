#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Unity Build Automation pre-export hook.
/// Keep the configured pre-export method as NeonSceneSetup.Create.
/// Applies Subway Dash 3D Android settings and advances the release versions.
/// </summary>
public static class NeonSceneSetup
{
    private const string PackageId = "com.neonsprint.threed";

    public static void Create()
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
        PlayerSettings.productName = "Subway Dash 3D";
        PlayerSettings.companyName = "Subway Dash Studio";
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        EditorUserBuildSettings.buildAppBundle = true;

        IncrementReleaseVersions();

        Debug.Log("[Subway Dash 3D] Cloud pre-export settings applied: " + PackageId +
                  ", min API 26, ARM64, IL2CPP, AAB.");
    }

    private static void IncrementReleaseVersions()
    {
        int currentCode = PlayerSettings.Android.bundleVersionCode;
        int nextCode = currentCode < 1 ? 1 : checked(currentCode + 1);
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
