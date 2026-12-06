# M11 — Umpire & Delivery Adjudication

## Flow
Physics and fielding report observations. `DeliveryAdjudicator` applies the current rules policy and produces one `DeliveryOutcome`. Pass that outcome exactly once to `InningsScoringEngine.RegisterDelivery`. Neither detectors nor UI update the scoreboard.

## Included
- Fair, wide and no-ball delivery calls with one-run penalty semantics inherited by M10.
- Four/six classification: ball has touched the ground before boundary crossing = four; crosses before touching ground = six.
- Boundary trigger detector and ball ground-contact tracker.
- Wicket impact event detector (impact is evidence, not an automatic bowled dismissal).
- Catch and run-out decision helpers.
- No-ball dismissal restrictions and wide-ball dismissal restrictions for the supported dismissal set.
- Unit tests for boundary classification, extras, catch/run-out decisions and invalid dismissals.

## Unity scene wiring
1. Add `BallGroundContactTracker` to the ball. Set the Ground layer mask to include the pitch and outfield surfaces.
2. Add `BoundaryLineDetector` to a trigger volume placed outside the boundary rope. The trigger must cover the full playable perimeter and be on a layer that can interact with the ball.
3. Add `WicketImpactDetector` to a non-trigger wicket collider. Use a separate wicket stump assembly/collider; impact alone must not decide bowled.
4. The match controller subscribes to detector events, resolves running/catch/wicket state and calls `DeliveryAdjudicator.Adjudicate`.
5. Submit the resulting outcome once to the scoring engine, then reset detectors for the next delivery.

## Important limitations
- This is not yet a complete laws-of-cricket implementation or autonomous third umpire.
- Boundary trigger must be positioned correctly and tested with actual ball physics; a trigger crossing alone does not infer whether a fielder touched the ball or whether a boundary save occurred.
- Catches require the future fielder controller to report clean control and ground-contact evidence. The helper does not animate or simulate a catch.
- Run-outs require the future running controller to report crease grounding and wicket-break timing. Wicket impact alone is not a run-out.
- Wides/no-balls require a future calibrated line/height/foot-fault adjudicator; this milestone accepts a call from gameplay.
- Legality for all rare dismissals, obstruction, double-hit, penalty runs, overthrow boundaries, short runs, dead ball and replacement deliveries remains incomplete.
- M10's compact extras model cannot yet represent simultaneous no-ball plus byes/leg-byes or all penalty-run combinations; this must be expanded before full match scoring.

## Validation
Source and EditMode test files are committed on the M11 feature branch. Unity compilation, EditMode execution, physics scene tests, and Android profiling have not been run.
