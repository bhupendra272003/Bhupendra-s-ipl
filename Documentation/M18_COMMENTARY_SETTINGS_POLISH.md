# M18 — Commentary Settings Integration Polish

- Exposes the selected TTS speech rate so the settings panel can restore the slider value when reopened.
- Keeps language, voice-enabled and speed controls synchronized without firing their change callbacks during UI refresh.
- Shows a clear missing-reference message if the voice controller has not been assigned.
- Existing Hindi/English language selection and optional offline Android TTS remain unchanged.

## Inspector checklist
- Assign MatchCommentaryPresenter and CommentarySpeechController.
- Assign a Toggle for voice, a Dropdown for language, a Slider (0.7–1.25) for speed, optional Stop button and a status Text.
- Ensure an EventSystem and Canvas GraphicRaycaster exist.
- Offline Hindi/English voices depend on the Android device's installed voice data. Text commentary remains the fallback.
- Unity compilation, scene wiring, Android APK and airplane-mode checks are still pending.
