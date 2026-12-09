# M90 — Android build preflight

## Purpose
Perform a low-cost repository-side gate before attempting a full Unity Android ARM64 build.

## Checks
- The custom `IPLLegends.EditorTools.AndroidBuildPipeline.BuildAndroidApk` entry point exists.
- The pipeline explicitly selects ARM64 and APK output rather than an Android App Bundle.
- The configured output path is `Build/Android/IPLLegends.apk`.
- Every enabled scene in `ProjectSettings/EditorBuildSettings.asset` exists in the repository.
- A GameCI Unity Builder v5 workflow reference exists.

## Boundaries
This preflight does not compile C#, activate Unity, install Android modules, validate scene Inspector references, build an APK, or prove Android-device behavior. Those remain separate gates. It does not modify gameplay, scenes, or the existing Android workflow.
