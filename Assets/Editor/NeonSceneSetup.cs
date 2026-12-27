#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Unity Build Automation pre-export hook.
/// Configure the cloud build's Pre-Export Method as NeonSceneSetup.Create.
/// This applies Zombie Defense: Last Stand Android player settings before the Android export.
/// </summary>
public static class NeonSceneSetup
{
    private const string PackageId = "com.zombiedefense.laststand";

    public static void Create()
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
        PlayerSettings.productName = "Zombie Defense: Last Stand";
        PlayerSettings.companyName = "Zombie Defense Studio";
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        EditorUserBuildSettings.buildAppBundle = true;

        Debug.Log("[Zombie Defense: Last Stand] Cloud pre-export settings applied: " + PackageId +
                  ", min API 26, ARM64, IL2CPP, AAB.");
    }
}
#endif
