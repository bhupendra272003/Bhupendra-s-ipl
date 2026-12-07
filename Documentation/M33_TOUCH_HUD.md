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

## Umpire / scorekeeper phase

When the ball settles, the HUD exposes a scorekeeper panel:
- **DOT, 1, 2, 3, 4, 5, 6** for a fair delivery result
- **WIDE** and **NO BALL** calls
- **BYE +1** and **LEG BYE +1** extras

These buttons create a `DeliveryAdjudicationInput` through `M33UmpireDecisionBuilder`, then submit it through `FieldingEvidenceSceneAdapter → MatchFlowCoordinator.SubmitFieldingAdjudication → FieldingDeliveryPipeline → DeliveryAdjudicator → InningsScoringEngine`. The existing scoring engine remains authoritative.

Physical evidence is not overridden by the selected score:
- The boundary sensor’s four/six classification replaces a conflicting manual run selection.
- Clean catch evidence can produce a caught dismissal.
- Confirmed wicket-break plus same-delivery crease timestamps can produce a run-out.
- Unsafe/short-of-crease contact is retained as run-out evidence but does not count as a completed run; only safe grounding advances the two-batter running state.
- The adapter only accepts submission after the ball has settled, and its delivery-scoped terminal guard prevents duplicate commits.

The panel is deliberately a **manual umpire/scorekeeper interface**, not a claim that the AI can infer every cricket outcome from the current graybox physics. Wide/no-ball detection, full ball-flight/run-count inference and non-fielding dismissals such as bowled/LBW/stumped are still future work. A scorekeeper can record these supported run/call outcomes; no score is inferred from proximity or animation alone.

The graybox still uses proxy geometry. Real player rigs, animation events, fielder hand/throw interactions, crease calibration, wicket calibration, camera polish and UI art remain pending. The generated Unity scene must be opened and tested in the Editor; this environment has not run Unity compilation, EditMode/PlayMode tests or Android device validation.


### Non-fielding dismissal controls
The generated umpire panel now renders **BOWLED**, **LBW**, **STUMPED** and **HIT WICKET** buttons. They route through `M33UmpireAdjudicationController` and the adapter's non-fielding dismissal path into `MatchFlowCoordinator.SubmitAdjudication` and `DeliveryAdjudicator`. The buttons are disabled until the ball is settled and remain disabled while a run is active, completed runs, boundary evidence, or a physical catch/run-out decision is present. The controller targets the active striker; the authoritative adjudicator still decides whether the selected dismissal is legal for the delivery. Caught and run-out are deliberately not exposed as manual buttons and still require physical evidence.
