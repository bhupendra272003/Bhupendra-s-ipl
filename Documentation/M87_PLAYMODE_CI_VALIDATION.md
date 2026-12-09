# M87 — Automated PlayMode physics regression gate

## Goal
Execute the Unity PlayMode suite on the M86 gameplay line using the already verified GameCI v5 Personal-license activation path. This closes the gap between authored physics regressions and actual Unity execution.

## Coverage
The workflow runs the complete `Tests/PlayMode` test assembly, including the physical multi-run and crease-trigger/run-out regressions introduced in M85 and M86, plus the existing scene-evidence and delivery-pipeline tests.

## Gate
- Use Unity Test Runner `v5.0.0-beta.1` with the verified Personal-license environment.
- Require a non-empty `artifacts/playmode-results.xml` result file.
- Require a non-zero discovered test count.
- Fail when the NUnit XML contains a failed test case.
- Upload test diagnostics even when validation fails.

## Scope boundaries
This is automated Unity PlayMode validation on a hosted runner. It does not prove final scene Inspector wiring, production collider calibration, Android-device performance, offline device behavior, or a complete playable game. Android APK generation remains a separate CI job.
