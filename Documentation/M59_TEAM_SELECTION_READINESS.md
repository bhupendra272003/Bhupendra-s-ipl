# M59 — Team Selection readiness gate

## Implemented
- Added a front-end policy that validates the selected career's persisted Playing XI using the existing `PlayingXISelectionPolicy`.
- Team Selection now displays an explicit ready/not-ready status based on a fresh load from `CareerSaveService`.
- The Match Setup navigation control is disabled until the saved XI is valid.
- Match Setup independently rechecks the home career and routes an invalid selection back to Team Selection with the validation errors visible.
- Added focused EditMode tests for missing-career handling.

## Data integrity
- No sample players, fabricated player IDs, or default roster records are created.
- The authoritative career save and Playing XI validation services remain unchanged.
- Existing two-career match bootstrap remains responsible for validating both teams and globally unique player IDs.

## Verification limits
- Source was reviewed against the existing `CareerSaveService`, `PlayingXISelectionPolicy`, and `MatchBootstrapService` APIs.
- Tests were added but not executed because no Unity Editor/test runner is available in this run.
- Scene import, C# compilation, touch playthrough and Android build/device validation remain pending.
