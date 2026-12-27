# Subway Dash 3D — build and first-device checklist

This checklist is part of the repository so the project can be completed without losing track of prerequisites.

## Stored in GitHub
- [x] Unity project version file (6000.7.1f1)
- [x] Unity package manifest
- [x] Main scene and scene build-list entry
- [x] Runtime gameplay script
- [x] Android AAB build helper
- [x] Android package ID configured in build scripts: com.neonsprint.threed
- [x] Android target settings in build helper: ARM64, IL2CPP, minimum API 26
- [x] Build/validation instructions
- [x] Build scripts increment Android versionCode and Unity bundleVersion before each build

## Must be installed or configured on the build machine
- [ ] Unity Editor 6000.7.1f1
- [ ] Android Build Support module
- [ ] Android SDK & NDK Tools module
- [ ] OpenJDK module
- [ ] Unity license activated
- [ ] Confirm Google Play Console's existing app ID is exactly com.neonsprint.threed
- [ ] Private upload keystore configured in Player Settings or Unity Build Automation
- [ ] Keystore password and alias stored privately, never in GitHub

## Must be tested before calling the game ready
- [ ] Open project and wait for Unity import to finish
- [ ] Run the project in Unity Play Mode
- [ ] Fix all Console errors and warnings that block the build
- [ ] Confirm the next versionCode is greater than the latest Play Console versionCode
- [ ] Build an Android App Bundle (.aab)
- [ ] Confirm the AAB file exists and has non-zero size
- [ ] Confirm the AAB package ID and signing certificate match the existing Play app
- [ ] Install a test build on a real Android device
- [ ] Test touch controls, auto-fire, soldier loss, supply crates, wave progression, and boss fight
- [ ] Test performance and screen layout on the target phone

## Art, audio, and online services (later upgrades)
- [ ] Replace primitive placeholders with polished soldier, zombie, crate, obstacle, and boss models
- [ ] Add animations, sound effects, and music
- [ ] Add rewarded ads only after the core game is stable; grant rewards only after the ad SDK confirms completion
- [ ] Add store, upgrades, and save data after the first stable device build

**Important:** GitHub can store source and settings, but it cannot install Unity modules on a phone, activate a Unity license, create or configure a private signing key on the user's machine, or prove that an AAB runs. Those steps require a real Unity build environment and device test.
