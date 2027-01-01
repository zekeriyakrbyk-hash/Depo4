#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Android;
using System.IO;
using System.Xml;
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
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.companyName = "Subway Dash Studio";
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        EditorUserBuildSettings.buildAppBundle = true;

        // Version is committed in ProjectSettings; do not increment during export.

        Debug.Log("[Subway Dash 3D] Cloud pre-export settings applied: " + PackageId +
                  ", min API 26, ARM64, IL2CPP, AAB.");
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
 
/// <summary>
/// Ensures the Android advertising ID permission is present in the generated
/// launcher manifest when the Google Play declaration says the app uses it.
/// </summary>
public sealed class SubwayDashAdIdManifestPostprocessor : IPostGenerateGradleAndroidProject
{
    private const string AndroidNamespace = "http://schemas.android.com/apk/res/android";
    private const string AdIdPermission = "com.google.android.gms.permission.AD_ID";

    public int callbackOrder { get { return 0; } }

    private static string FindLauncherManifest(string callbackPath)
    {
        if (string.IsNullOrEmpty(callbackPath))
            return null;

        DirectoryInfo current;
        try
        {
            current = new DirectoryInfo(Path.GetFullPath(callbackPath));
        }
        catch
        {
            return null;
        }

        // Unity may pass the Gradle project root or the unityLibrary module folder.
        // Walk upward so both callback path layouts resolve to the same launcher manifest.
        for (int depth = 0; current != null && depth < 5; depth++)
        {
            string rootManifest = Path.Combine(
                current.FullName, "launcher", "src", "main", "AndroidManifest.xml");
            if (File.Exists(rootManifest))
                return rootManifest;

            // Also support callbacks that point directly at the launcher module.
            if (string.Equals(current.Name, "launcher", System.StringComparison.OrdinalIgnoreCase))
            {
                string moduleManifest = Path.Combine(
                    current.FullName, "src", "main", "AndroidManifest.xml");
                if (File.Exists(moduleManifest))
                    return moduleManifest;
            }

            current = current.Parent;
        }

        return null;
    }

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string manifestPath = FindLauncherManifest(path);
        if (string.IsNullOrEmpty(manifestPath))
        {
            Debug.LogError("[Subway Dash 3D] Generated launcher manifest not found. Callback path: " + path);
            return;
        }

        Debug.Log("[Subway Dash 3D] Editing generated launcher manifest: " + manifestPath);

        XmlDocument document = new XmlDocument();
        document.Load(manifestPath);
        XmlElement root = document.DocumentElement;
        if (root == null || root.Name != "manifest")
        {
            Debug.LogError("[Subway Dash 3D] Generated Android manifest has an invalid root element.");
            return;
        }

        XmlNodeList permissions = root.GetElementsByTagName("uses-permission");
        foreach (XmlNode permission in permissions)
        {
            XmlAttribute name = permission.Attributes == null ? null :
                permission.Attributes["name", AndroidNamespace];
            if (name != null && name.Value == AdIdPermission)
            {
                Debug.Log("[Subway Dash 3D] AD_ID permission already exists.");
                return;
            }
        }

        XmlElement adId = document.CreateElement("uses-permission");
        adId.SetAttribute("name", AndroidNamespace, AdIdPermission);
        XmlNode application = root.SelectSingleNode("application");
        if (application != null)
            root.InsertBefore(adId, application);
        else
            root.AppendChild(adId);

        document.Save(manifestPath);
        Debug.Log("[Subway Dash 3D] Added AD_ID permission to generated Android manifest.");
    }
}
#endif
