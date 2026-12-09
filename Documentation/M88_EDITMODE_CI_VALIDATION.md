# M88 — Automated EditMode regression gate

## Goal
Run the project's complete Unity EditMode test suite on the same isolated gameplay line as M87, using the GameCI v5 Personal-license activation path.

## Coverage
The workflow discovers and runs the EditMode test assemblies, including match lifecycle, innings scoring, bowling quota, batting decisions, running decisions, run-out adjudication, fielder action timing, franchise progression, and persistence regressions.

## Gate
- Run Unity Test Runner `v5.0.0-beta.1` in `EditMode`.
- Require a non-empty `artifacts/editmode-results.xml` file.
- Require a non-zero NUnit testcase count.
- Fail when the NUnit XML reports a failed test case.
- Upload diagnostics even when the workflow fails.

## Scope boundaries
This workflow is a test-execution gate, not proof of PlayMode physics, generated-scene Inspector wiring, Android device behavior, or a successful APK. M87 remains the separate PlayMode gate. No gameplay source, scene, Android build workflow, or `main` branch is modified.
