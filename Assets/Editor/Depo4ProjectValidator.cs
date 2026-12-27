#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class Depo4ProjectValidator
{
    [MenuItem("Subway Dash/Validate Project Files")]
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
                Debug.LogError("[Subway Dash 3D] Missing required file: " + path);
                missing++;
            }
            else
            {
                Debug.Log("[Subway Dash 3D] OK: " + path);
            }
        }

        bool androidSupported = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
        Debug.Log("[Subway Dash 3D] Android Build Support installed: " + androidSupported);

        if (missing == 0 && androidSupported)
            EditorUtility.DisplayDialog("Subway Dash 3D validation", "Required project files are present and Android Build Support is available. This does not replace a real build or device test.", "OK");
        else
            EditorUtility.DisplayDialog("Subway Dash 3D validation", "Missing files: " + missing + "\nAndroid Build Support: " + androidSupported + "\nSee the Unity Console and Docs/BUILD_CHECKLIST.md.", "OK");
    }
}
#endif
