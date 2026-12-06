# M16 — Offline Hindi/English Voice Commentary

## Goal
Add optional spoken commentary to the existing M14/M15 text commentary without adding a cloud dependency, paid asset, account, or runtime network requirement.

## Implementation
- `CommentarySpeechController` is an optional scene component that listens to `MatchCommentaryPresenter.SpeechRequested`.
- Android builds use the platform `android.speech.tts.TextToSpeech` service through Unity's `AndroidJavaObject` bridge.
- The controller inspects installed voices and rejects voices that require a network connection or report the `notInstalled` feature.
- Speech is opt-in and can be toggled with `SetVoiceEnabled(bool)`; playback speed is configurable with `SetSpeechRate(float)`.
- Only important events are eligible: wickets, boundaries, and M15 match-event calls. Routine dots, singles, wides and no-balls remain text-only to avoid constant speech.
- Speech is queued in event order. Disabling voice stops the current utterance.
- A minimal Android manifest merge adds the TextToSpeech service query required for package visibility on Android 11+; no INTERNET permission is added.
- Editor and non-Android builds retain text commentary and do not attempt Android calls.

## Scene wiring
1. Add `CommentarySpeechController` to the match scene's commentary/audio service object.
2. Assign the existing `MatchCommentaryPresenter` reference.
3. Add a UI toggle and connect it to `SetVoiceEnabled(bool)`. Keep it off by default until the player opts in.
4. Optionally connect a speech-rate slider to `SetSpeechRate(float)`.
5. Subscribe a small status label to `VoiceStatusChanged` so players know when offline voice data is missing.
6. Test Hindi and English voices separately on target Android devices with airplane mode enabled.

## Device prerequisites and limitations
- Android's TTS engine and the selected language voice data must already be installed locally. Voice availability differs by device, Android version, and TTS engine.
- The code refuses network-required voices and voices marked as not installed. If no suitable voice is available, the game continues with M15 on-screen commentary and no network fallback.
- The first implementation selects an installed offline Hindi voice for mixed/Hindi lines. The English voice-selection path is intentionally conservative and needs device-level validation before claiming reliable bilingual voice switching.
- Android TTS voice quality is device-provided; this is not a custom studio commentator recording or a voice clone.
- The feature is not yet wired to an authored Unity scene or settings menu.

## Validation
EditMode tests cover speech eligibility and safe fallback. Unity compilation, test execution, Android APK build, Android 11+ manifest merge, Hindi/English voice selection, airplane-mode playback, lifecycle/resume behavior, audio mixing, and device profiling remain pending.

## Free/offline integrity
No paid Unity asset, cloud TTS service, API key, account, or runtime internet permission is introduced.
