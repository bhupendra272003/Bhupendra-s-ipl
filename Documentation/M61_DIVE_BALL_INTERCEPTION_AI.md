# M61 — Dive-to-Ball Interception & Recovery AI

## Delivered

- Fielding positioning now supplies every generated fielder with live ball position, velocity, and pitch-ground height.
- Physical dives are reserved for low-ball opportunities: the ball must be within a configurable height, distance, and speed envelope, in addition to M60's grounded dynamic-body, active-chase, close-range, and cooldown checks.
- Default low-ball envelope: 1.25 world units above the configured field ground, 4.5 units from the fielder, and 24 units/second maximum ball speed. Tune these values against the final Unity pitch scale.
- During a dive, the fielder continuously steers toward the latest predicted interception target and clamps each Rigidbody.MovePosition step to the remaining distance. This avoids the fixed-duration overshoot that could carry a fielder past a moving target.
- The coordinator refreshes interception context even when the ball slows, while its existing trajectory predictor continues to select the ground intercept for active ball movement.
- Corrected the M60 chase-controller property declarations so the source contains normal C# line breaks rather than escaped newline text.

## Safety and authority

- High airborne balls do not trigger a ground dive; fielders continue ordinary chase positioning.
- Dive movement requires a live ball-interception context; without it, the fielder safely uses normal chase movement.
- The dive never forces possession or changes the ball's velocity/parent. Actual collection still requires `TryCollectBall` to pass radius/speed checks and `FieldingEvidenceSceneAdapter.ReportFielderCollection`.
- Run, boundary, run-out, stumping, and wicket decisions remain with the match adjudication systems.
- Recovery still blocks normal chase movement for the configured M60 recovery window.

## Validation status

- EditMode tests cover low-ball context, height, distance, speed, non-finite values, and negative measurements.
- Tests have been authored but not run in Unity. Unity import/compile, physics PlayMode, pitch-scale calibration, full-match regression, Android build, and device testing remain outstanding.
