# M94 — Android device smoke-test plan

## Status
Prepared; execution is blocked until M92 produces a verified APK artifact. This document is a test protocol, not evidence that the game has been installed or tested on a device.

## Target device
First validation target: Android 12 / API 31, ARM64-capable device. Record the exact device model, Android build, available storage, APK SHA-256, install result, and test date when executing.

## Entry criteria
- M92 EditMode and PlayMode NUnit gates both pass.
- M92 APK build, output verification, and artifact upload all succeed.
- APK SHA-256 is recorded and matches the downloaded artifact.
- Android package ID is confirmed from the built APK before installation.
- Device has sufficient free storage and battery.

## Test sequence

### A. Installation and launch
1. Download the APK artifact from the successful M92 workflow run.
2. Verify the SHA-256 against the workflow output.
3. Install on the Android 12 device. Record any install warning or failure verbatim.
4. Launch the game from the launcher and record cold-start result and time.
5. Force-stop and relaunch; confirm no first-launch-only dependency.

### B. Offline behavior
1. Close the game.
2. Enable Airplane mode and confirm Wi-Fi/mobile data are disabled.
3. Launch the game.
4. Navigate through the available main menu, franchise hub, team selection, and match setup screens.
5. Start a match if the build exposes the complete flow.
6. Record any network-required dialog, missing asset, loading hang, or crash.
7. Repeat after force-stop while still offline.

### C. Match configuration and bowling rules
Run a separate match for each available over format:
- 5 overs: no bowler may exceed 1 over.
- 10 overs: no bowler may exceed 2 overs.
- 20 overs: no bowler may exceed 4 overs.

For each format, record the bowler, overs delivered, whether the UI prevents an illegal extra over, and whether the match flow completes. Do not infer correctness from the selection screen alone; validate actual delivery progression and over allocation.

### D. Stability and usability
- Navigate back and forward across all available screens.
- Check touch targets, text clipping, orientation behavior, and safe-area layout.
- Play at least one complete innings and record frame drops, freezes, audio issues, or crashes.
- Background and resume the app once.
- Confirm progress and settings behavior after a cold restart, if persistence is implemented.

## Result sheet
For every step use one status: PASS, FAIL, BLOCKED, or NOT TESTED. Attach screenshots or screen recordings for failures. Include device model, Android version, APK version, package ID, SHA-256, and concise reproduction steps.

## Exit criteria
The Android release candidate is not device-verified until all critical installation, offline launch, core navigation, match-flow, and bowling-limit checks pass on a physical device. CI success alone is not a substitute for this test.
