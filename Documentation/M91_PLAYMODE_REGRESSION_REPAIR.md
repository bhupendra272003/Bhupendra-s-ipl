# M91 — PlayMode regression repair

## Verified baseline
The M89 Unity run discovered 30 PlayMode tests: 26 passed and 4 failed. The failures were:
- `BallPlaneCrossingProducesDeliveryScopedWideAndHeightEvidence` — the test changed stroke-reach calibration after the crossing and expected already-captured evidence to be recomputed. Calibration is sampled at the crossing, so the second calibration is now tested on a fresh delivery.
- `SensorReportsUnsafeThenSafeThenUnsafeGroundingTransitions` — the fixture did not configure the ground layer mask before registering a ground contact. The test now explicitly configures the test ground collider's layer.
- `AdapterCanBeginCurrentDeliveryFromActiveMatchFlowState` and `UnsafeCreaseEvidenceDoesNotCountAsACompletedRun` — the tests advanced the internal state machine directly but did not set the coordinator-owned active delivery ID that the production launch path normally creates. The fixture now synchronizes that ID before re-enabling the adapter.

## Scope
These changes correct test setup and lifecycle assumptions; they do not weaken assertions or bypass the PlayMode suite. No production gameplay source or scenes were modified in this milestone.

## Validation
A fresh Unity PlayMode CI run is required. Passing is not claimed until the M91 runner reports all discovered tests passing and the NUnit XML validation step succeeds.
