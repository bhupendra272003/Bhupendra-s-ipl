# M98 — Android APK metadata audit

## Purpose
Add an inspection gate after the Unity Android ARM64 build and before artifact upload. The audit reads the actual generated APK rather than guessing Android configuration from absent tracked Unity Player Settings.

## Checks
- Resolve Android SDK Build Tools `aapt` in the build environment.
- Read APK package metadata using `aapt dump badging`.
- Require a readable application package ID.
- Require a readable `minSdkVersion`.
- Report `targetSdkVersion` when present.
- Require the APK native-code declaration to include `arm64-v8a`.
- Upload the inspection output as a separate artifact.

## Important distinction
This workflow can report the package ID and SDK levels embedded in the generated APK. It does not change the project's Player Settings or choose a minimum Android version on the user's behalf. A successful metadata audit also does not prove installation or gameplay on a physical phone.

## Build gates
The workflow inherits the M96 EditMode and PlayMode NUnit validation and the Android ARM64 APK generation step. All gates must pass before the APK and metadata artifacts are uploaded.
