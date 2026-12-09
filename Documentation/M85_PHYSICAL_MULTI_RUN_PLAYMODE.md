# M85 — Physical multi-run PlayMode validation

## Scope
M84 proves that the movement controller chooses a new crease when a run attempt token changes. M85 adds a coroutine-based PlayMode test that lets Unity's actual FixedUpdate and Rigidbody.MovePosition loop execute.

## Scenario
- Start a delivery through MatchFlowStateMachine and FieldingEvidenceSceneAdapter.
- Start a run and wait on physics frames until the batter Rigidbody reaches the non-striker crease.
- Submit both batters' safe-grounding evidence and verify the first run completes.
- Immediately start the second run in the same resumed frame, without an intermediate non-running FixedUpdate.
- Wait until the same batter Rigidbody returns to the striker crease, submit the second crossing evidence and verify two completed runs.

## Boundaries
The test creates controlled blockout crease-zone colliders and reports simulated crease-trigger evidence through the adapter. It does not claim final production-scene calibration, real foot/bat contact quality, wicket-break physics or full 5/10/20-over match validation.

## Validation
- PlayMode test source and current PlayMode test assembly have been inspected.
- UnityTest is authored but has not been executed in Unity.
- Unity compilation, EditMode/PlayMode run results, production-scene physics calibration and Android ARM64 build remain pending.
