# M33 delivery-legality evidence resolver

The M33 legality resolver is a deterministic bridge between calibrated scene observations and the existing umpire/scoring path.

## Supported observations

- Front-foot line crossing
- Confirmed illegal delivery action
- Configured waist-high and above-head full-toss conditions
- Configured bouncer-limit breach
- Configured fielding-restriction breach
- Wide-guideline crossing at the batter's plane, batter reachability, and bat/batter contact

The resolver returns **Incomplete**, **Fair**, **Wide**, or **NoBall**. No-ball observations take precedence over wide observations. A wide requires all three wide-specific conditions: the calibrated guideline was crossed at the batter's plane, the batter could not reach the ball with a normal stroke, and no bat/batter contact was recorded.

## Integration

1. A scene/rules observer creates one `M33DeliveryLegalityEvidence` record for the current delivery.
2. The observer must set `hasDeliveryIdentity`, `deliveryId`, and `evidenceComplete` only after the required sensors have produced valid observations.
3. Call `M33DeliveryLegalityResolver.Resolve(evidence)`.
4. Pass the result to `M33UmpireAdjudicationController.SubmitResolvedLegality(result)`.
5. The controller rejects incomplete results and rejects results whose delivery ID differs from `FieldingEvidenceSceneAdapter.ActiveDeliveryId`. It automatically submits only Wide/NoBall; Fair still requires the scorekeeper to adjudicate batter runs, boundaries, byes, or leg-byes.

## Calibration and limitations

This is an evidence resolver, not a camera/physics AI. It does **not** derive front-foot faults, waist height, batter reachability, wide guidelines, bouncer counts, or fielding restrictions from raw coordinates. Those observations must be produced by separately calibrated sensors/rule state and tagged to the active delivery. Do not set `evidenceComplete` merely because a ball has settled.

The current model is a configurable game-rules profile. Before claiming official IPL/MCC compliance, configure it against the competition's current playing conditions and test each sensor at multiple batter stances, handedness, pitch ends, and camera/physics scales. In particular, batter reachability and the wide guideline are contextual and must not be reduced to a fixed world-space X threshold.

Unity compilation, scene calibration, EditMode execution, PlayMode execution, Android build, offline-device testing, and profiling remain pending.
