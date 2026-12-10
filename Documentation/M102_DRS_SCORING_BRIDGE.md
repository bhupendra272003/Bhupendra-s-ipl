# M102 — DRS scoring bridge

M102 converts a validated, delivery-scoped review resolution into the existing authoritative scoring input and submits it through MatchFlowCoordinator via FieldingEvidenceSceneAdapter.

The bridge accepts non-fielding dismissal outcomes (bowled, LBW, stumped and hit wicket) or a reviewed not-out outcome. It checks that the review delivery matches the live settled delivery, that the review result agrees with its original/final decisions, and that wicket state matches the final call. Completed running runs are carried into the score input.

This is an integration seam, not automatic review evidence collection or a finished scene UI. A scene must connect the bridge, and a trusted review evidence resolver must supply the resolution. Catch/run-out reviews remain on their evidence-backed fielding path and are not accepted here.
