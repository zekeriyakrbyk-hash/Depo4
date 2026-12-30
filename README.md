# Subway Dash 3D

Unity 3D mobile game project. Unity editor version: **6000.7.1f1**. Current project version: **1.0.160** (Android versionCode **160**).

## Current source baseline
- Three-lane road and a friendly squad.
- Continuous automatic fire at approaching zombies.
- Blue supply crates: normal crates add one soldier; special crates double the squad.
- Road obstacles and zombies can reduce the squad when they reach it.
- A giant boss ends each horde. Boss health scales by wave: 1,000, 2,000, 3,000, 4,000...
- Boss encounter supports left/right lane movement while automatic fire continues.
- Runtime visuals include a three-lane road with dashed dividers, sidewalks, road edges, low-poly city buildings, lit windows and street lamps.
- Friendly squad members and cartoon-style enemies are assembled from detailed low-poly body parts: torso, face, eyes, helmet or hair, articulated arms and legs, boots, armor and equipment.
- Character limbs receive a lightweight procedural run-cycle animation; squad members are grouped as complete character roots so movement stays together.
- Blue supply crates have metal bands, a medical-style plus marking and a distinct double-bonus badge; orange-and-white road barricades have support legs and warning beacons.
- The boss is built as an enlarged stylized character rather than a single capsule.
- The HUD shows wave, team size and defeated count; horde and boss gameplay both include on-screen left/right lane controls, with swipe and keyboard support.
- Friendly squad members move between lanes; projectiles visibly travel from the squad to approaching targets, with hit timing matched to projectile travel.
- Startup exceptions are logged and shown on-screen instead of leaving an unexplained blank scene.
- These are procedural low-poly models built from Unity primitives and materials, not imported professional character meshes or motion-capture animations.

## Android target
- App name: Subway Dash 3D
- Package ID: `com.neonsprint.threed`
- Minimum Android API configured by the editor build helper: 26
- Architecture: ARMv7 + ARM64
- Scripting backend: IL2CPP
- Output: Android App Bundle (.aab)

## Touch start and drag controls
- Touch dragging continues to steer the complete squad horizontally within the three-lane play area; the fixed player position is intentional because the road and approaching enemies provide forward motion.
- Squad automatic fire uses a `Time.time` deadline with a 0.34-second interval, while every living soldier fires and weapon upgrades retain their existing multi-shot behavior.
- The scene waits on a ready screen; the first screen tap starts wave 1 immediately.
- While playing, dragging a finger left or right changes lanes repeatedly without lifting the finger.

## Input compatibility
- Player Settings use the legacy Input Manager because the gameplay controller reads `UnityEngine.Input`; this prevents the Input System-only runtime exception that would stop the frame update loop.

## Mobile UI adaptation
- `Assets/Scripts/MobileScreenAdapter.cs` scales the Canvas for portrait/landscape and applies the device safe area.
- Attach it to a full-stretch `SafeAreaRoot` RectTransform directly under the root Canvas, then place all HUD/menu elements under that object.

## Build preparation
Open this project in Unity 6000.7.1f1. Install Android Build Support including Android SDK & NDK Tools and OpenJDK through Unity Hub. In the Unity Editor, use **Subway Dash > Configure Android + Build AAB**. For Unity Build Automation, keep the pre-export method set to **NeonSceneSetup.Create**.

The checked-in Unity `bundleVersion` and Android `versionCode` are synchronized at 1.0.160 / 159. Increase both together for the next release, after checking the latest version in Google Play Console.

A secure upload keystore must be configured privately before a signed release AAB can be produced. Never commit keystore files or passwords to this repository. See `Docs/ANDROID_SIGNING.md` for local Unity and Unity Build Automation signing steps.

## Main scene
- `Assets/Scenes/Main.unity` contains a portrait Main Camera, a Directional Light, and a `Depo4 Runtime` bootstrap object with the `Depo4Game` component.
- The runtime reuses the authored camera and light, creating fallbacks only if they are missing.

## Validation status
The source files and build helper are stored in GitHub. This repository has **not yet been compiled by the Unity Editor**, run on an Android device, or verified to produce a working AAB. The checklist in `Docs/BUILD_CHECKLIST.md` records the remaining external setup and tests.
