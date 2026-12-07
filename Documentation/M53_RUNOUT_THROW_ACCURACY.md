# M53 — Run-out Throw Accuracy

## Implemented

- Adds an accuracy-aware throw trajectory overload to `FieldingBallControlPolicy`.
- Keeps the original throw API as a 100%-accuracy compatibility path.
- Adds a serialized 0–100 throw-accuracy attribute to each `FielderBallControlController`, defaulting to 82.
- Uses a stable fielder-ID hash to produce bounded, deterministic lateral error. The same fielder therefore produces reproducible throw behaviour in offline matches.
- Adds `SetThrowAccuracy` so a future player-attribute binder can supply each squad member's fielding rating.
- Adds EditMode tests for perfect accuracy, lower-rated deviation, invalid inputs, deterministic error and backwards compatibility.

## Existing run-out authority retained

Physical stump/bail displacement remains observed by `WicketBreakStateSensor`. Crease grounding remains reported by `BatterCreaseGroundingSensor`. `FieldingEvidenceSceneAdapter` collects delivery-scoped evidence, and the existing `RunOutAdjudicationService` remains the authority for the final dismissal decision. A near miss or ball impact does not award a wicket.

## Integration still required

The current generated graybox fielders use the default throw accuracy until a roster/player-attribute binder calls `SetThrowAccuracy`. Wicket prefabs still need their bail/stump transforms assigned to the sensors in the runtime scene. Unity import/compile, EditMode/PlayMode execution, Android build and device validation are not claimed in this environment.
