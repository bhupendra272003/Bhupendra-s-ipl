# M97 — Unity 6 font compatibility regression guard

## Purpose
Prevent the Unity 6 built-in font incompatibility discovered during M92/M95 Android APK generation from returning unnoticed.

## Coverage
- Rejects any `Arial.ttf` built-in resource reference in the match-scene builder.
- Counts every `Resources.GetBuiltinResource<Font>` lookup and requires a matching `LegacyRuntime.ttf` resource argument.
- Runs as Unity EditMode tests in CI.

## Scope
This protects the generated match-scene HUD font lookups. It is not a substitute for the full PlayMode suite, Android ARM64 APK build, or physical-device offline smoke test.
