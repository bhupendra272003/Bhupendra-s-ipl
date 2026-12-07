# M63 — Fielder Throwing Under Pressure & Run-Out Execution

## Throw decision and release
- Added a pressure-aware throw overload to `FielderBallControlController`.
- Pressure is normalized from 0 (calm) to 1 (maximum pressure).
- A configurable maximum accuracy penalty (default 18 percentage points) is applied linearly and clamped to 0–100.
- Existing callers of `TryThrowAt(target)` retain their previous behavior by using zero pressure.
- Added `FieldingSceneIntegration.TryPressureThrowAtNearestWicket` to target the nearer wicket while requiring possession and an active delivery.

## Determinism and evidence
- Existing stable fielder-ID error remains the deterministic lateral deviation source.
- Throw evidence is still reported only when a valid release is about to occur.
- The new pressure parameter does not directly change score, dismissals, or batter run state.

## Run-out authority
- The existing wicket-break sensors, crease-grounding evidence, batter running state, and `RunOutAdjudicationService` remain authoritative.
- A throw reaching the wicket is not itself a run-out. The wicket must physically break and the correct batter must be unsafe at the relevant end/time under existing adjudication rules.
- This milestone does not invent automatic run-out outcomes or bypass evidence submission.

## Tests and validation
- Added EditMode policy tests for calm/pressured accuracy and invalid inputs.
- Tests are authored but not executed in Unity.
- Unity import/compile, physics PlayMode, full-match run-out regression, Android build, and device validation remain outstanding.
