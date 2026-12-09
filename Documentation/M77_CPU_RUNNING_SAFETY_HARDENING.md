# M77 — CPU running decision safety hardening

## Scope
M77 hardens the M70 conservative single-run policy before further Play Mode calibration.

## Changes
- Rejects wicket counts outside the supported innings range (0–9 for a live delivery).
- Rejects negative, NaN and infinite nearest-fielder distances.
- Rejects timing-quality evidence outside the normalized 0–1 range or containing NaN/infinity.
- Rejects non-finite velocity components and non-finite velocity magnitude calculations before applying speed/clearance thresholds.
- Keeps the existing conservative clearance thresholds and boundary guard.
- Adds EditMode regression cases for malformed wicket counts, invalid distances, invalid timing quality and non-finite velocity inputs.

## Authority boundary
This policy only decides whether CPU batting may submit a single-run intent. It does not award runs, move score, decide a run-out, or bypass crease/wicket evidence. Match adjudication remains authoritative.

## Validation status
- Source changes committed to `feature/m77-running-ai-safety`.
- Regression tests authored; **not executed** in Unity.
- Unity compilation, EditMode execution, generated-scene validation, PlayMode running/crease calibration, full 5/10/20-over regression and Android ARM64 build remain pending.
- No APK or successful test result is claimed.
- This PR is stacked on M66 and must not be merged directly to main.
