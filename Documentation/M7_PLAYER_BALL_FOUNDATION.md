# M7 — Player and Ball Physics Foundation

## Included
- CricketPlayerBlockoutRig generates a simple original visual mannequin with kit, skin, pads, shoes and named hand/head/spine anchors.
- CricketBallPhysics configures a Rigidbody cricket ball with continuous collision detection, gravity, configurable swing force and a simple spin/Magnus approximation.
- Ball collision and stop events are exposed for a future match-engine adapter.

## Player blockout setup
1. Create an empty GameObject at a player spawn anchor.
2. Add CricketPlayerBlockoutRig and choose **Build Player Blockout Rig** from the component context menu.
3. Adjust Kit Color, Skin Color and Scale in the Inspector.
4. The generated mannequin has no gameplay colliders, Animator, skeleton or cricket animation clips. It is only a layout/scale placeholder.
5. Replace it with an original or properly licensed skinned character for production.

## Ball setup
1. Create a sphere GameObject and add Rigidbody, SphereCollider and CricketBallPhysics.
2. Set the sphere radius near 0.036 m for a regulation-sized ball.
3. Use a Physics Material on the SphereCollider and ground collider to tune bounce and friction.
4. Call ConfigureAerodynamics before Launch to set swing and spin parameters.
5. Subscribe to Bounced for presentation effects only. The match engine must determine runs, boundaries, dismissals and extras.

## Physics design
- Rigidbody gravity supplies the flight arc.
- Continuous Dynamic collision detection reduces tunnelling at high speed.
- Interpolation smooths rendered motion between physics ticks.
- Swing is a configurable lateral acceleration.
- Spin uses a simplified Magnus-style acceleration approximation, not a validated cricket-ball aerodynamics model.
- Tune values with real Unity simulation and device profiling; defaults are prototype values.

## Safety and correctness boundaries
- This script does not decide whether a delivery is wide/no-ball, does not count legal balls and does not award runs or wickets.
- The match engine remains authoritative and must resolve all cricket rules.
- Never treat a collision callback alone as a wicket or boundary.
- No rigged human likeness, licensed team marks or commercial animation pack is included.

## Validation
Static source review only. Unity compilation, scene setup, physics tuning, EditMode/PlayMode tests and Android profiling remain pending.
