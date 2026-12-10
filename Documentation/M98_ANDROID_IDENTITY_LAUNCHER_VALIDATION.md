# M98 — Android application identity and launcher validation

## User-approved Android identity
- Application label: BHUPENDRA IPL LEGENDS
- Company: BCR GROUP
- Package ID: com.bcrgroup.ipllegends
- Version: 1.0 (version code 1)
- Architecture: ARM64
- Output: Build/Android/IPLLegends.apk

## Changes
The Android build pipeline explicitly sets the product name, company name, package identifier, version, and ARM64 APK settings immediately before building. This avoids relying on missing/untracked Unity PlayerSettings project configuration for these identity values.

## Validation
The workflow runs the existing EditMode and PlayMode suites, builds the APK, then inspects the built package with Android aapt. It requires the expected package ID, application label, a launchable activity, and an ARM64 native library directory before uploading the APK artifact.

## Scope and limitations
This validates the built APK's manifest and ABI payload in CI. It does not prove installation or successful launch on the user's physical Android device; that remains a required manual smoke test. The application icon is not changed by this milestone.


## M98 follow-up — explicit launcher registration
The initial APK passed package name, application label, and ARM64 checks but failed the `aapt dump badging` launcher check: no `launchable-activity` was reported. The Android plugin manifest now explicitly contributes a `MAIN` / `LAUNCHER` intent filter for Unity's `com.unity3d.player.UnityPlayerActivity`, marked exported for Android 12+. CI must rebuild and confirm `launchable-activity` before the artifact is considered installable. This is a manifest-level repair candidate; only a successful rebuilt APK and physical-device launch can confirm resolution.


## Root cause confirmed: Unity 6 application entry mismatch
Unity 6 defaults new projects to the GameActivity entry point. The custom project manifest initially registered UnityPlayerActivity, so the selected entry point and declared launcher activity did not match. The build pipeline now explicitly sets `PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity`, matching the manifest activity. The activity also declares `unityplayer.UnityActivity` metadata. The M98 workflow checks the final APK for a launchable activity to prevent recurrence.

## CI efficiency
The workflow is triggered by pull-request updates and manual dispatch only. The previous push + pull_request trigger combination caused duplicate builds for the same branch updates.
