# M33 Touch HUD and First Delivery Controls

The Editor-only scene builder now creates a runtime touch HUD in addition to the M33 graybox field.

## Generate the scene

1. Open the Unity project in Unity 6 LTS.
2. Wait for script compilation.
3. Run **IPLLegends → M33 → Build Match Scene Graybox**.
4. Open `Assets/Scenes/M33_MatchScene.unity` and inspect the generated hierarchy before Play Mode.

The builder creates the `M33_TouchHUD` Canvas with a screen-space overlay, CanvasScaler, GraphicRaycaster and an EventSystem when one is not already present.

## Controls

### Bowling phase
- Select Fast, Swing, Seam, Off Spin or Leg Spin.
- Adjust power with the slider.
- Drag inside the pitch target pad to set line and length.
- Press **BOWL** to submit a `BowlingDeliveryCommand` through `BowlingControlPanel → MatchInputRouter → MatchFlowCoordinator`.

### Ball in flight / batting phase
- Select Defensive, Ground or Loft.
- Choose Cover, Straight or Square Leg as the initial direction presets.
- Press **PLAY SHOT** to queue a timestamped `BattingShotCommand`.
- Press **RUN** to set running intent and **CANCEL** to stop that intent.

The current batting direction buttons are intentionally a small starter set. The underlying direction enum supports all eight directions; a full swipe/gesture batting pad remains future work.

### Squad-change gates
- **NEXT BATTER** uses a generated placeholder identity and calls `MatchFlowCoordinator.SetNextBatter`.
- **NEXT BOWLER** uses a generated placeholder identity and calls `MatchFlowCoordinator.SetNextBowler`.

These are graybox-only placeholder roster choices, not a production squad-selection or player-eligibility UI.

## Current playable boundary

This work connects touch input to the existing bowling launcher and batting-contact command path. It does not yet complete a fully playable scored delivery loop. After the ball settles, the scene still requires umpire/AI adjudication evidence; the HUD explicitly displays that adjudication input is not yet wired. Physics contact does not directly award runs or wickets.

The graybox still uses proxy geometry. Real player rigs, animation events, fielder hand/throw interactions, crease calibration, wicket calibration, camera polish and UI art remain pending. The generated Unity scene must be opened and tested in the Editor; this environment has not run Unity compilation, EditMode/PlayMode tests or Android device validation.
