# Depo4 — Zombie Siege

A Unity 3D mobile prototype for a three-lane zombie-survival shooter.

## First playable prototype
- Runtime-built 3D road, lighting, camera, soldier squad, zombies, blue supply crates, obstacles, and boss.
- Automatic fire; the player does not dodge ordinary zombie waves.
- Blue crates grant one soldier; special 2x crates double the current squad.
- Each zombie or obstacle reaching the squad costs one soldier.
- A giant boss ends each wave. Boss health is 1,000, 2,000, 3,000, 4,000... per wave.
- Boss attacks are telegraphed by a lane warning. Drag left/right to evade while automatic fire continues.
- The project uses simple generated 3D primitives for the first playable baseline; final character art, animations, audio, rewarded ads, and device optimization are later upgrades.

## Unity version
Open with Unity 6000.7.1f1 (Unity 6).

## Android
Use the menu **Depo4 > Configure Android + Build AAB** in Unity Editor to set the Android package ID to `com.neonsiege.depo4`, ARM64, IL2CPP, and AAB output.
The Android build still requires a locally installed Unity Android Build Support module and a secure upload-signing key. Do not commit keystores or passwords.

## Status
Source baseline committed. It has not yet been compiled in Unity or tested on a physical Android device, so this is not a verified AAB.
