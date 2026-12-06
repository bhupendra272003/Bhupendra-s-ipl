# M17 — Commentary HUD Settings

## Scope
Connect the M14/M15 text presenter and M16 offline speech service to a match-scene settings panel using Unity uGUI. This milestone supplies the controller and Inspector wiring contract; it does not create a complete Unity scene or visual prefab.

## Component setup
1. Add `MatchCommentarySettingsPanel` to a settings-panel GameObject in the match scene.
2. Assign the existing `MatchCommentaryPresenter` and `CommentarySpeechController`.
3. Assign a uGUI Toggle for voice on/off.
4. Assign a uGUI Dropdown. If it has no options, the component adds Hindi + English, Hindi, and English at runtime.
5. Assign a Slider with a recommended range of 0.7 to 1.25 and default value 0.98.
6. Assign an optional Stop Voice button and a Text label for voice readiness/status.
7. Ensure the scene has an EventSystem and a GraphicRaycaster on the Canvas.
8. Ensure `CommentarySpeechController` is on an active GameObject and references the same presenter.

## Behavior
- Dropdown changes call `MatchCommentaryPresenter.SetLanguage` and refresh visible commentary/feed.
- Voice toggle calls `SetVoiceEnabled`; voice defaults off until the player opts in.
- Speech-rate slider calls `SetSpeechRate`.
- Stop button cancels current speech.
- Status text reports Android TTS initialization, offline voice availability, and fallback state.
- The controller unsubscribes listeners on disable to avoid duplicate callbacks.

## Validation
Three EditMode tests cover language/index mapping and safe fallback. Unity compilation, UI scene wiring, Android APK build, airplane-mode TTS, accessibility, and device testing remain pending.
