# M67 — Offline Opponent Command Adapter

## Implemented
- Adds `OfflineOpponentDecisionService` to convert M65 batting and M66 bowling recommendations into the exact `BattingShotCommand` and `BowlingDeliveryCommand` types already consumed by the existing input/gameplay pipeline.
- Maps bowling plan types to delivery types, line to the pitch pad's -1..+1 axis, and length to the launcher's yorker-to-short 0..1 axis.
- Rejects invalid timestamps, invalid batting directions, invalid policy inputs and exhausted bowler quotas.
- Adds EditMode tests for command creation, spin/yorker mapping, quota rejection and invalid inputs.

## Important boundary
This is the deterministic decision/command adapter, not yet the complete live CPU player. A scene-level opponent director still needs to determine when a CPU batter should queue a shot, when a CPU bowler should release a delivery, and which side is human-controlled. The current match flow owns legal delivery start, timing, physics and scoring; this service does not bypass those authorities.

## Validation
Source and test files are committed. Unity compilation and test execution are pending because this environment cannot run the project's Unity Editor or Android player.
