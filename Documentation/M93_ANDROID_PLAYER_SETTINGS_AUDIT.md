# M93 — Android Player Settings audit

## Purpose
Verify that Android build identity and platform settings are committed with the Unity project, rather than silently depending on editor-local defaults.

## Audit scope
- A non-empty, tracked `ProjectSettings/ProjectSettings.asset`.
- Expected Android application identifier, bundle version, minimum SDK, and target SDK setting keys.
- Well-formed custom Android manifest XML.
- At least five enabled scenes in the Unity Build Settings asset.

## Initial repository finding
At the M93 audit start, the tracked `ProjectSettings/` directory contains only `EditorBuildSettings.asset` and `ProjectVersion.txt`. It does **not** contain `ProjectSettings.asset`. Therefore the Android application ID, app version, and SDK policy cannot currently be verified from version-controlled project settings.

The audit intentionally reports this as a blocker. It does not invent a package ID, SDK level, or release version and does not alter production player settings.

## Next required decision
The project owner must confirm the Android package identifier (for example, a reverse-DNS value under a domain they control) and the minimum Android version. After confirmation, commit the Unity Player Settings asset and rerun this audit.

## Safety
This is an isolated draft milestone based on M92. It does not change `main`, gameplay code, or the existing APK workflow. A passing audit would establish configuration traceability only; it would not prove an APK installs or runs on a physical device.
