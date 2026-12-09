# M82 — Conservative CPU additional-run decisions

## Scope
M70 allowed the CPU batting side to attempt one conservative run after contact. M82 adds continuation decisions after a completed run, using live fielding evidence rather than blindly starting another run.

## Decision gates
- Only consider another run after at least one run has been completed and the previous attempt is no longer Running.
- Keep a configurable per-shot cap from one to three runs (default three).
- Require an active delivery, no confirmed boundary, no fielder in controlled possession, at least 8 metres of nearest-fielder clearance and a loose-ball speed no greater than 14 metres/second.
- Reject malformed distances, speeds and run limits.

## Integration
The CPU requests the next run through FieldingEvidenceSceneAdapter.ReportRunStarted. BatterRunningState, crease sensors, wicket-break evidence and authoritative run-out/scoring services still resolve the outcome. A started attempt immediately changes the state to Running, preventing duplicate starts on subsequent frames.

## Limitations
This is a conservative prototype decision based on current ball/fielder positions and speed. It is not a full trajectory prediction, human tactical model or PlayMode-calibrated third-run estimator. The maximum number of runs per shot is configurable and defaults to three.

## Validation
- Source review completed and new files re-fetched from the M82 branch.
- EditMode tests authored but not executed in Unity.
- Unity compilation, EditMode/PlayMode execution, complete 5/10/20-over regression and Android ARM64 build remain pending.
