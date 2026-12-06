# M3 — Match Presentation Foundation

## Included
- MatchHudState: read-only snapshot for score, wickets, legal overs, target, required run rate and player cards.
- MatchHudPresenter: renders that snapshot into assigned uGUI Text components.
- MatchInputRouter: forwards batting, running and bowling requests to gameplay without deciding outcomes.
- MatchCameraFollow: lightweight target-follow fallback; later replaced by Cinemachine shot states.
- SafeAreaFitter: fits the HUD root to Android display cutouts and safe areas.

## HUD wiring
1. Create a Screen Space - Overlay Canvas; set Canvas Scaler to Scale With Screen Size (1920 x 1080 reference).
2. Add SafeAreaFitter to the full-screen HUD root RectTransform.
3. Add MatchHudPresenter to a controller object. Assign Text fields for team, score, overs, target, required run rate, striker, non-striker, bowler and status.
4. Put the score strip at the top, player cards below it, and touch controls in the lower safe area.
5. Use large controls (minimum 48 dp; preferably 64 dp for primary actions). Keep the ball flight area visually clear.

## Input hand-off
1. Add MatchInputRouter to MatchRoot and assign the existing batting and bowling panels.
2. Subscribe the match engine to ShotRequested, RunIntentChanged and DeliveryRequested.
3. Call SetBattingTurn(true) for a human batting turn; false for a human bowling turn.
4. Validate turn ownership, innings state, timing, legal delivery and bowler quota in the match engine before changing match state.
5. Keep EventSystem configured with Input System UI Input Module and the Canvas configured with Graphic Raycaster.

## Score and over correctness
- legalBalls counts only legal deliveries. Wides and no-balls must not increment it.
- Overs display as completed overs plus remaining legal balls (for example, 7.4).
- Required run rate = runs needed / remaining legal balls x 6.
- The HUD is view only. It must not mutate score, dismissals, extras or innings transitions.

## Camera and scene setup
- Add MatchCameraFollow to the gameplay camera and assign a focus Transform (initially a batter or pitch-centre anchor).
- Offsets are blockout starting values, not final broadcast camera tuning.
- When Cinemachine camera states are introduced, disable/remove this fallback component so two scripts do not write the camera transform.

## Scene hierarchy checklist
- MatchRoot: match engine adapter (future), MatchInputRouter, HUD state publisher (future).
- World: pitch/crease blockout, boundary/stadium blockout, player spawn anchors, ball spawn/release anchor.
- CameraRig: gameplay camera and one camera controller (follow fallback OR Cinemachine).
- Canvas_MatchHUD: Canvas Scaler, SafeAreaRoot + SafeAreaFitter, score strip, player cards, batting and bowling controls.
- EventSystem: Input System UI Input Module.
- World/player models, animations and stadium are intentionally not included yet.

## Validation status
Code and wiring documentation only. Unity compilation, EditMode tests, scene construction, touch tests and Android profiling remain pending. This is not yet a playable match, finished 3D stadium, character asset pack or APK.
