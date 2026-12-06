# M21 — Rules, persistence and cricket-world audit fixes

## Bugs found and repaired

### Delivery adjudication
- Fair deliveries with completed byes or leg-byes could lose the completed running runs when the explicit extras field was zero.
- The adjudicator now uses completed runs as the fallback bye/leg-bye total, keeps them out of batter runs, and leaves them uncharged to the bowler.
- No-ball byes retain the separate one-run no-ball penalty while keeping bye/leg-bye runs off the bowler's figures.
- Regression coverage includes fair byes, fair leg-byes and no-ball byes.

### Season ledger lifecycle and save validation
- Starting a new match while an innings was still open silently discarded the active innings participant/bowler sets. The ledger now rejects that transition until EndInnings is called.
- Performance snapshots now reject unsupported snapshot versions, duplicate rows, missing row identities and negative counters.
- CareerSaveService validates the nested season ledger before writing, preventing malformed season stats from replacing the last known-good career save.
- Tests cover open-innings protection, future snapshot versions, negative counters and transfer-aware aggregation.

### Procedural cricket world
- The generated outfield and pitch were render-only meshes with no collision surface. The ball could fall through the ground and never settle for adjudication.
- Generated static mesh objects now receive MeshCollider components.
- Generated materials are tracked and disposed when the world is rebuilt, cleared or the builder is destroyed, avoiding repeated editor/runtime material leaks.
- The player mannequin builder had the same generated-material leak on every rebuild; it now tracks and disposes its kit/skin/pad/shoe materials and cleans up on destruction.
- Tests assert that outfield/pitch collision surfaces exist and that rebuilding does not duplicate the generated root.

## Remaining audit limitations
- These are source-level fixes. Unity compilation and tests have not been run in the Unity Editor.
- The full match scene still needs to be assembled and wired: player rigs, bat collider, ball, pitch/outfield, launcher, input router, coordinator, HUD, commentary presenter and camera.
- Fielding still has no pickup/throw/catch/relay implementation; the current fielder controller is pursuit-only.
- Impact Player selection validates and updates its team-state model, then emits an event. A full XI/bench/fielding-slot owner and two-innings MatchFlowCoordinator integration remain necessary.
- The match prototype remains one innings per coordinator instance; full two-innings orchestration, tournament progression and season award presentation are not yet complete.
- Android build, performance profiling and physical-device input/TTS checks remain outstanding.
