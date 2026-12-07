# M62 — Ground-Ball Pickup, Diving Collection & Fielder Recovery

## Scope
M62 hardens the existing ground-ball collection/recovery loop without introducing a second possession system.

## Collection authority
- Automatic pickup continues to retry through `FielderBallControlController.TryCollectBall`.
- A successful pickup still requires an active delivery, valid fielder/hand/ball references, physical collection radius, acceptable ball speed, and successful `FieldingEvidenceSceneAdapter.ReportFielderCollection`.
- The controller's `HasPossession` lock prevents repeated collection attempts after a successful pickup.
- The dive itself never attaches, stops, or grants possession to the ball.

## Rolling-ball and dive behavior
- M61's live ball position/velocity/ground-height context remains the source for low-ball dive eligibility.
- Rolling balls inside the configured speed envelope can be chased/intercepted; balls outside the configured envelope do not trigger a physical ground dive.
- Pickup remains governed by the existing physical radius and speed policy. Reaching the interception point is not itself a collection.

## Recovery animation bridge
- Added an optional Animator trigger named `Recover` to `FielderAnimationBridge`.
- The chase controller requests it once, after the physical-dive recovery window expires.
- Missing Animator/controller/parameter remains a safe no-op.
- No animation clips, Animator Controller assets, prone pose, ragdoll, or final fielder models are included.

## Authority and boundaries
- No scoring, run-out, stumping, boundary, or wicket decision is made here.
- Existing match evidence and adjudication services remain authoritative.
- No teleportation, collider disabling, or forced ball possession is introduced.

## Validation status
- EditMode tests were added for recovery-trigger timing and the possession lock against duplicate automatic collection attempts.
- Tests are authored but have not been run in Unity in this environment.
- Unity import/compile, physics PlayMode, full-match regression, Android build, and device testing remain outstanding.
