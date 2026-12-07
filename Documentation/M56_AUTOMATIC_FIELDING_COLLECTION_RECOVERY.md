# M56 — Automatic Fielding Collection & Ball Recovery

## Scope

M56 connects the existing M51–M55 fielding chase and possession systems so a fielder can attempt a controlled pickup automatically while an active delivery is in progress.

## Runtime behaviour

- Each generated fielder's `FielderBallControlController` now has automatic collection enabled by default.
- The controller checks at a configurable retry interval (default 0.12 seconds), rather than polling every physics frame.
- An attempt is permitted only when there is no current possession, an active delivery exists, the ball/body and fielder/hand references are valid, and the retry time has elapsed.
- The attempt then passes through the existing `TryCollectBall` method. The existing distance and ball-speed policy remains authoritative for physical pickup.
- Failed attempts are retried, allowing a fielder to close the remaining distance or wait for the ball to slow. Once possession is secured, automatic attempts stop.
- The existing evidence adapter remains the only path for recording a controlled collection. The ball is attached to the hand anchor only after evidence is accepted.

## Safety and adjudication boundaries

- Chase proximity alone is not collection evidence.
- This change does not award runs, boundaries, catches, run-outs or stumpings.
- Wicket-break sensors, crease-grounding evidence, and the existing match adjudication services remain authoritative.
- Automatic pickup can be disabled per controller through its inspector setting or `AutomaticCollectionEnabled` property.
- The retry interval is clamped to at least 0.05 seconds at runtime.

## Not included

This milestone does not add dive/slide animation, a physical dive capsule, goalkeeper-style save animation, fielder locomotion animation, or final character models. Those require animation/rig integration and scene validation; they are not simulated by teleporting a fielder or ball.

## Validation status

EditMode tests were added for the pure automatic-retry gate, including readiness, cooldown, possession, inactive-delivery, missing-reference, and non-finite-time cases. Tests have been authored but **not run in Unity**. Unity import/compile, PlayMode, full-match and Android device validation remain outstanding.
