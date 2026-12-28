# Android plugin folder — Subway Dash 3D

This folder is the Unity Android plug-in extension point.

## Current configuration
- Package ID: `com.neonsprint.threed`
- Minimum Android API: 26
- Target architectures: ARMv7 and ARM64
- Scripting backend: IL2CPP
- Build output: Android App Bundle (.aab)
- Unity Editor: 6000.7.1f1

These settings are maintained by `Assets/Editor/NeonSceneSetup.cs` and
`ProjectSettings/ProjectSettings.asset`.

## Manifest and Gradle templates
No custom `AndroidManifest.xml` or Gradle template is enabled at present.
Unity generates and merges its default Android manifests and Gradle project
for the selected Unity version. Keeping those defaults avoids replacing
Unity's launcher activity or introducing incompatible Gradle template
versions. Add a custom manifest or template only when a specific Android
plug-in requires it, and enable the matching Custom Main Manifest / Custom
Gradle Template option in Player Settings at the same time.

Do not place upload keystores, passwords, signing credentials, or service
account files in this folder or in Git. Configure signing privately in Unity
Player Settings or Unity Build Automation.
