# M4 — Procedural Cricket World Blockout

## Purpose
This milestone creates a free, original scene blockout so the project can move into 3D iteration without importing paid or unlicensed stadium assets. It is deliberately a geometric foundation, not a finished photorealistic stadium.

## Add it to Unity
1. Open the project in Unity 6.
2. Create/open a scene named `Match`.
3. Create an empty GameObject named `CricketWorld`.
4. Add `CricketWorldBlockoutBuilder` from the Presentation scripts.
5. Use the component context menu: **Build Cricket World Blockout**.
6. Save the scene. Use **Clear Generated Cricket World** before rebuilding if you want to remove the generated geometry.

The builder can also build on Play when `Build On Play` is enabled. It is disabled by default to avoid surprising scene changes.

## Generated geometry
- Oval outfield and boundary rope.
- Prepared central pitch, popping creases and two sets of wickets.
- Four stepped stand blocks with simple material variation.
- Striker, non-striker, bowler, ball release, umpire, fielder and camera anchors.
- Optional directional key light.

## Scene and gameplay integration
- Use the generated anchors as initial spawn points for player prefabs.
- Assign `Camera Broadcast Anchor` or `Camera High Wide Anchor` as camera targets only after adding a dedicated target Transform.
- The match engine remains responsible for ball movement, fielding decisions, score and rules.
- The generated geometry does not include player models, crowd meshes, seats, roof structures, LED boards, audio, collision-ready turf or realistic pitch texture.

## Visual upgrade path
1. Replace blockout materials with original PBR turf, clay, painted crease, concrete and seat materials.
2. Build detailed stand architecture and roof trusses in Blender.
3. Add crowd instancing/LOD and stadium lighting rigs.
4. Add licensed or original player models, rigging and cricket-specific animation clips.
5. Tune camera shots, post-processing and shadows on actual Android devices.

## Performance notes
- Stand tiers are combined into one mesh object per row, not thousands of individual seat GameObjects.
- Use LODs, baked lighting and texture atlases for the final stadium.
- Keep realtime shadow casters limited on mobile.
- This builder has not yet been run in Unity Editor or profiled on Android hardware.
