# M84 — Run-attempt identity and PlayMode relatching

## Verified integration gap
M82 used AttemptStartedAt to detect a new run in BatterRunningMotionController. This is not a unique identity: two attempts can start during the same frame and share the same Time.timeAsDouble value. If the controller does not observe an intermediate non-running physics frame, it can keep the previous target crease.

## Fix
- Add a monotonic AttemptSequence to BatterRunningState.
- Increment it only after a new run successfully starts; rejected overlapping starts do not increment it.
- Relatch BatterRunningMotionController's target whenever the attempt sequence changes, independent of timestamp equality.

## Regression coverage
- EditMode tests verify sequence changes for two starts at the same timestamp and remains stable for rejected duplicate starts.
- PlayMode component test sets up a match coordinator, fielding evidence adapter, Rigidbody batter proxy and both crease zones. It verifies first-run direction and immediate second-run relatching without an intervening FixedUpdate.

## Validation limits
Test source, Unity assembly compatibility and implementation have been inspected. These tests have not been executed by Unity in this environment. Unity compilation, EditMode/PlayMode execution, real collider/animation calibration, full 5/10/20-over regressions and Android ARM64 build remain pending.
