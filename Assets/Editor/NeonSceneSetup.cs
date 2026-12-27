#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Unity Build Automation pre-export hook.
/// Configure the cloud build's Pre-Export Method as NeonSceneSetup.Create.
/// This applies Depo4's Android player settings before the Android export.
/// </summary>
public static class NeonSceneSetup
{
    private const string PackageId = "com.neonsiege.depo4";

    public static void Create()
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
        PlayerSettings.productName = "Depo4 Zombie Siege";
        PlayerSettings.companyName = "Depo4 Studio";
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        EditorUserBuildSettings.buildAppBundle = true;

        Debug.Log("[Depo4] Cloud pre-export settings applied: " + PackageId +
                  ", min API 26, ARM64, IL2CPP, AAB.");
    }
}
#endif
