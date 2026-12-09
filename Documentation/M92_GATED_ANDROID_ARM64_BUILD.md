# M92 — Gated Android ARM64 APK build

## Purpose
Prepare a real Android ARM64 APK attempt that cannot start unless both Unity regression suites pass.

## Gates
1. Unity EditMode tests run and their NUnit XML must be present, non-empty, discover at least one test, and contain no failed cases.
2. Unity PlayMode tests run under the same checks.
3. Only after both gates pass does GameCI Unity Builder v5 build the Android package using `IPLLegends.EditorTools.AndroidBuildPipeline.BuildAndroidApk`.
4. The workflow verifies the non-empty `Build/Android/IPLLegends.apk`, prints its size and SHA-256, then uploads the APK artifact.

## Limitations
This is a CI build attempt, not proof of device compatibility. A successful artifact still needs installation and gameplay smoke tests on supported Android hardware. No APK is claimed until the workflow actually uploads one. Unity activation still depends on the repository's configured Unity secrets.
