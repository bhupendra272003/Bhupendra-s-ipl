# M58 — Advanced Relay Throw & Multi-Fielder Coordination

## Delivered

- Added a deterministic relay-target policy that selects an eligible teammate ahead of the carrier, between the carrier and the selected wicket, within a configurable throw distance and corridor.
- Candidate scoring favors low lateral deviation and then shorter pass distance. Exact score ties retain the earlier XI/anchor index for reproducible offline behavior.
- Added receiver eligibility checks requiring a live delivery, ball Rigidbody, fielder identity, hand anchor, and no existing possession.
- Added `FieldingSceneIntegration.TryBeginRelayThrow`: the current carrier releases toward the selected teammate's hand anchor using the existing throw/evidence path.
- The receiver is not credited with a collection merely because it was selected. M56 automatic collection must physically secure the ball within its existing radius and speed limits.
- Once the receiver has possession, the integration releases a second throw toward the wicket selected for the initial carrier. The existing throw and collection evidence adapter remains the only reporting path.
- Pending relay state is cleared when the delivery ends or fielding is stopped.

## Configuration

- `relayMaximumPassDistance`: maximum carrier-to-relay distance (default 18 Unity units).
- `relayCorridorHalfWidth`: maximum lateral distance from the carrier-to-wicket line (default 5 Unity units).

The receiver must be forward of the carrier and before the wicket along the route. A candidate outside the pass radius, corridor, or active fielding XI is ignored.

## Authority and limitations

This is a presentation/fielding orchestration layer. It does not award runs, declare a run-out, break stumps, infer batter grounding, or replace `RunOutAdjudicationService` / the existing match-flow adjudication path. A successful relay only records the physical collection and throw observations through `FieldingEvidenceSceneAdapter`.

The current graybox fielder hand anchors are used as pass targets. Final player rigs, hand-catch animation, animation-event synchronization, tactical relay selection based on batter movement, and physical wicket/bail validation remain future work. The initial wicket target is retained for the relay sequence; runtime playtesting should validate whether a later batter-position-aware target refresh is needed.

## Validation status

EditMode tests have been added for forward/corridor selection, ineligible candidates, invalid inputs, and deterministic tie-breaking. They have not been executed in Unity in this environment. Unity import/compile, PlayMode simulation, full-over regression, Android build, and device testing remain outstanding.
