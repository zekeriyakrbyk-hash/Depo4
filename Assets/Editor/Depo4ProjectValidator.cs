#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class Depo4ProjectValidator
{
    [MenuItem("Depo4/Validate Project Files")]
    public static void ValidateProjectFiles()
    {
        string[] required =
        {
            "Assets/Scenes/Main.unity",
            "Assets/Scripts/Depo4Game.cs",
            "Assets/Editor/Depo4AndroidBuildSetup.cs",
            "Packages/manifest.json",
            "ProjectSettings/ProjectVersion.txt",
            "ProjectSettings/EditorBuildSettings.asset"
        };

        int missing = 0;
        foreach (string path in required)
        {
            if (!File.Exists(path))
            {
                Debug.LogError("[Depo4] Missing required file: " + path);
                missing++;
            }
            else
            {
                Debug.Log("[Depo4] OK: " + path);
            }
        }

        bool androidSupported = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
        Debug.Log("[Depo4] Android Build Support installed: " + androidSupported);

        if (missing == 0 && androidSupported)
            EditorUtility.DisplayDialog("Depo4 validation", "Required project files are present and Android Build Support is available. This does not replace a real build or device test.", "OK");
        else
            EditorUtility.DisplayDialog("Depo4 validation", "Missing files: " + missing + "\nAndroid Build Support: " + androidSupported + "\nSee the Unity Console and Docs/BUILD_CHECKLIST.md.", "OK");
    }
}
#endif
