# M98 — Android application identity and launcher validation

## User-approved Android identity
- Application label: IPL LEGENDS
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
