# M95 — Unity 6 built-in font compatibility

## Root cause
The M92 gated Android build passed both Unity regression suites but failed during the custom match-scene generation step. Unity Editor 6000.3.30f1 rejects the legacy built-in font resource name `Arial.ttf` and explicitly requires `LegacyRuntime.ttf`. This exception occurred in `M33MatchSceneBuilder.CreateCommentaryText`, before APK generation.

## Repair
- Updated the generated commentary HUD font lookup to `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")`.
- No gameplay rules, assets, player settings, package identity, or main-branch files were changed.
- Added a dedicated gated Android ARM64 workflow for this repair branch. It repeats EditMode and PlayMode NUnit gates before attempting APK generation and artifact upload.

## Acceptance criteria
1. EditMode NUnit XML is present, non-empty, discovers tests, and has zero failures.
2. PlayMode NUnit XML is present, non-empty, discovers tests, and has zero failures.
3. Match-scene generation completes without the obsolete Arial built-in font exception.
4. A non-empty `Build/Android/IPLLegends.apk` is produced, SHA-256 is printed, and the APK artifact is uploaded.

A successful CI build is still not a physical-device test. The Android offline smoke-test plan remains a separate required step.

## CI status
The branch push should trigger the M95 workflow; inspect the associated run before treating any acceptance criterion as complete.

## Follow-up correction
The first fix updated only one legacy reference and missed three remaining Arial.ttf references in the scene builder. The follow-up correction replaced all three. The new CI run must verify the corrected source.
