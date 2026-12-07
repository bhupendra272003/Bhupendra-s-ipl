# M60 — Physical Diving & Sliding System

## Delivered

- Replaces the previous close-range sprint-only trigger with a grounded, physics-backed horizontal dive burst for generated fielders.
- A dive can start only when the fielder has a non-kinematic Rigidbody, has active chase intent, is within the configured trigger distance, is grounded by a downward physics probe, and its cooldown has expired.
- During the bounded dive window, the Rigidbody advances with collision-aware `MovePosition`; the controller then enters a configurable recovery window before normal chase movement resumes.
- The optional animation bridge receives the existing `Dive` trigger only when the physical movement starts.
- Generated graybox fielder capsules now receive dynamic Rigidbodies with interpolation, continuous-dynamic collision detection, and frozen rotation to keep the prototype stable.
- Added EditMode policy tests for body presence, dynamic-body requirement, ground contact, chase state, range, cooldown, and invalid numeric input.

## Authority and safety boundaries

- This is a controlled horizontal dive/slide movement primitive, not a full prone ragdoll or authored slide animation.
- Ground contact is checked with a configurable raycast. The default ground mask includes all layers; projects should set it to the pitch/ground layers to avoid unintended hits.
- Generated fielders need a collidable pitch surface. If the ground probe fails, the fielder safely falls back to ordinary chase movement.
- The movement uses Rigidbody collision-aware motion and does not disable colliders, teleport the fielder, force ball possession, or override ball physics.
- Ball collection still occurs only through `FielderBallControlController.TryCollectBall` and its existing evidence adapter. Run-out/wicket adjudication remains unchanged.
- Non-generated rigs must provide a dynamic Rigidbody and suitable ground-probe setup to use physical dives. Kinematic or Rigidbody-free rigs retain ordinary chase behavior.
- The dive/recovery durations and speed multiplier are serialized tuning values and should be calibrated against the final pitch scale and player rigs.

## Validation status

- EditMode tests were added but have not been executed in Unity in this environment.
- Unity import/compile, PlayMode physics, pitch-collider validation, full-match regression, Android build, and physical-device testing remain outstanding.
