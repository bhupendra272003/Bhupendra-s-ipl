# M83 — Multi-run state regression coverage

## Scope
M82 lets the CPU request a further run after a completed crossing. M83 adds direct regression coverage for the rules-layer BatterRunningState that tracks run starts, grounding, strike rotation and cancellations.

## Coverage
- Three consecutive completed runs, including strike rotation after each pair of grounding events.
- One batter reaching the opposite crease does not complete a run on its own.
- Duplicate/overlapping run starts are rejected.
- Wrong-end and unknown-batter grounding evidence is rejected.
- Cancellation clears partial grounding without awarding a run and permits a later attempt.
- Active attempts cannot be reset for a new delivery or have strike swapped for an over-end.
- Invalid start timestamps are rejected.

## Authority boundary
The tests cover the existing deterministic rules state only. Scene physics, trigger calibration, run-out evidence and final scoring still require Unity PlayMode validation.

## Validation
- Tests authored against the existing rules-layer BatterRunningState.
- EditMode tests have not been executed in Unity.
- Unity compilation, EditMode/PlayMode execution, full 5/10/20-over regression and Android ARM64 build remain pending.
