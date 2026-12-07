# M59 — Advanced Fielding Animation Bridge

## Delivered

- Added `FielderAnimationBridge`, an optional adapter between fielding gameplay events and a Unity Animator.
- Locomotion updates the optional `MoveSpeed` float and `IsChasing` bool parameters.
- Physical possession updates the optional `HasBall` bool.
- Actual ball collection and release request optional `Collect` and `Throw` triggers.
- M57's close-range movement burst requests an optional `SprintBurst` trigger. It deliberately does not request the `Dive` trigger: M57's burst is a ground locomotion speed primitive, not a physical dive.
- A `Dive` trigger method is available for a future physical dive implementation, but is not fired by the current burst.
- The bridge checks Animator parameter existence and type before setting values. Missing Animator components, controllers, or parameters safely no-op, preserving graybox/offline operation.
- Generated fielder rigs now include the bridge component. A future visual rig can provide an Animator on the fielder root or a child object without changing ball adjudication.

## Animator controller contract

Optional parameters (exact names are configurable on the bridge):
- Float: `MoveSpeed`
- Bool: `IsChasing`
- Bool: `HasBall`
- Trigger: `SprintBurst`
- Trigger: `Collect`
- Trigger: `Throw`
- Trigger: `Dive` (reserved for a future physical dive implementation)

The Animator controller must define the matching parameter types and transitions/clips. No animation clips or player models are bundled by this milestone. If a parameter is absent or has a different type, it is ignored.

## Safety boundaries

Animation is presentation only. Animator state does not grant ball possession, count a collection, release the ball, award runs, break stumps, or adjudicate wickets. Existing physical ball-control and evidence pathways remain authoritative. The current graybox capsules have no Animator and therefore continue to move and handle the ball as before.

## Validation status

EditMode coverage checks generated rig bridge presence and safe no-op behavior without an Animator. Tests have been authored but not executed in Unity. Unity import/compile, Animator-controller integration with real clips, PlayMode timing, full-match regression, Android build, and device validation remain outstanding.
