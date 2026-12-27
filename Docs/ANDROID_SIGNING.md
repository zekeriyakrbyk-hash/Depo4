# Android signing — Subway Dash 3D

## Security rule
Never commit an upload keystore (.keystore or .jks), keystore password, key alias password, service-account JSON, or other signing secret to GitHub. The repository .gitignore excludes common keystore extensions and build outputs; keep those exclusions in place.

## Unity Editor signing (local build)
1. Open the project in the matching Unity Editor.
2. Go to Edit > Project Settings > Player > Android > Publishing Settings.
3. Enable Custom Keystore and select the same upload keystore used for the existing Google Play app.
4. Enter the keystore password and key alias details in the Unity signing UI. Do not paste passwords into source files, README files, or GitHub commits.
5. Build a signed Android App Bundle and test it.

## Unity Build Automation (cloud build)
Configure the same Android upload signing credential used by the existing Play app in the Unity Build Automation dashboard using its secure keystore/credential workflow for the selected build target. Keep the keystore and passwords in the service's protected credential storage, not in repository files or ordinary environment values committed to Git.

## ProjectSettings.asset
Unity creates and maintains ProjectSettings/ProjectSettings.asset when the project is opened and settings are saved in the Editor. This repository currently does not contain that file. Do not fabricate it by hand: open the project in the correct Unity Editor, configure non-secret project settings, then inspect the generated diff before committing. If the file contains any signing secret or local absolute path, do not push that sensitive value.

## Current repository status
- App name: Subway Dash 3D
- Package ID configured by build scripts: com.neonsprint.threed
- Keystore file: not stored in this repository
- Signing credentials: not configured or verified in this repository
- ProjectSettings/ProjectSettings.asset: not yet generated/committed
- A signed AAB: not yet built or verified

**Google Play update requirement:** the package ID must exactly match the existing Play Console app, and the signing certificate must match the existing app's accepted upload key. A package ID change cannot update a different existing Play app. Confirm the app ID in Play Console before uploading.

A valid release signing key must be backed up privately and retained for future updates. Losing it can prevent updates unless the applicable Play App Signing recovery process is available.
