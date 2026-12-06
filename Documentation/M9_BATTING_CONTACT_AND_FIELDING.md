# M9 — Batting Contact and Fielding Chase Foundation

## Included
- `BattingContactController` listens for shot commands and resolves the first collision between the bat collider and the cricket ball.
- `ShotTimingEvaluator` grades timing against a configurable ideal lead window.
- Shot direction is translated into a field direction relative to a batter-facing reference.
- Defensive, ground and loft shots use different prototype launch angles and power.
- `FielderChaseController` provides a basic chase-to-ball movement prototype and arrival event.

## Batting scene setup
1. Add a dedicated bat GameObject to the batter. Add a non-trigger BoxCollider or CapsuleCollider sized to the bat face.
2. Ensure the bat participates in Unity physics collisions. For a moving bat, use a kinematic Rigidbody on the bat or a suitable Rigidbody on the batter hierarchy; avoid adding competing non-kinematic rigidbodies to the same hierarchy.
3. Add `BattingContactController` to the bat collider object.
4. Assign the scene's `MatchInputRouter` and a transform whose forward axis points from the batter toward the field.
5. Ensure the ball has a Rigidbody, SphereCollider and `CricketBallPhysics`.
6. During a delivery, tap Defensive/Ground/Loft, swipe a direction, then tap the shot/timing button. The command remains pending until bat-ball contact or until explicitly cleared by the gameplay flow.

## Timing model
- The current prototype assumes the shot input should precede contact by about 0.14 seconds.
- A configurable tolerance maps input lead error to a 0–1 quality value.
- Perfect/Good/Early/Late are prototype feedback grades, not final skill-balanced gameplay.
- Calibrate timing using actual Unity ball flight and device input latency.

## Fielding chase setup
1. Add `FielderChaseController` to a fielder root.
2. Optionally assign a Rigidbody. A non-kinematic Rigidbody uses MovePosition/MoveRotation; otherwise the prototype moves the transform directly.
3. Call `SetTarget(ballTransform)` when the ball becomes fieldable.
4. Subscribe to `ReachedBallArea` for a future pickup/catch decision.

## Rules and gameplay boundaries
- Bat-ball contact only changes ball velocity and emits a result. It does not award runs, boundaries, catches, wickets or dismissals.
- Fielders only chase; they do not pick up, throw or catch the ball yet.
- The authoritative match engine must own delivery state, contact windows, run completion, boundary detection, fielder outcomes and score updates.
- A missed shot does not currently produce an automatic defensive animation or wicket.

## Validation
Static source review only. Unity compilation, physics collision testing, EditMode/PlayMode tests, animation integration and Android profiling remain pending.
