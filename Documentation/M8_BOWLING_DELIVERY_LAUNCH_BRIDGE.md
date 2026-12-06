# M8 — Bowling Delivery Launch Bridge

## What this adds
Connects the existing touch bowling UI to the M7 Rigidbody ball prototype. A release command now has a concrete path from the power/type/line/length controls to a physics launch.

## Scene wiring
1. Use the 3D pitch blockout scene and create four empty transforms:
   - `ReleasePoint`: ball hand/release position above the ground at the bowler end.
   - `YorkerEnd`: target position near the batter's crease.
   - `ShortEnd`: target position nearer the bowler.
   - `PitchRightReference`: transform whose local right axis points across the pitch.
2. Add a Sphere with Rigidbody, SphereCollider and CricketBallPhysics.
3. Add BowlingDeliveryLaunchController to a scene object.
4. Assign the ball, release point, yorker end, short end, pitch-right reference and BowlingControlPanel in the Inspector.
5. Make sure the ball and pitch have appropriate colliders and the ball starts clear of the floor.
6. Press Play, choose a delivery type, drag the pitch target pad, adjust power and tap Release.

## Input mapping
- Length 0 = yorker/full target near the batter.
- Length 1 = short target near the bowler.
- Line -1 to +1 offsets the landing target across the pitch.
- Delivery type selects prototype pace and swing/spin treatment.
- Power scales the selected base pace and movement.

## Integration events
- `DeliveryLaunched`: command accepted and ball launched.
- `BallContact`: raw Unity collision notification for presentation or future contact classification.
- `BallSettled`: ball has slowed to the configured stop threshold.

## Important gameplay boundary
This bridge is not yet the authoritative delivery resolver. It does not classify a bounce as a legal delivery, wide, no-ball, run, boundary, wicket or dismissal. The future MatchEngine must classify events, apply the selected MatchRuleset, update OverProgress and score, and reject illegal commands. Collision notifications must never directly award runs or wickets.

## Tuning and validation
Speeds and aerodynamic forces are prototype tuning values. The ballistic launch calculation aims the initial velocity at the selected landing point under the current Physics.gravity. Swing/spin forces can alter that path. Tune in the Unity Editor with a regulation pitch scale.

Static source review only. Unity compilation, PlayMode tests, scene wiring, collision testing and Android performance profiling remain pending.
