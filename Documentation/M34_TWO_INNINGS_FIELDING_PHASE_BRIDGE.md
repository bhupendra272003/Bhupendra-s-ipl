# M34 — Two-innings fielding phase bridge

## Purpose

The M33 fielding-phase schedule reads one live innings score from the current Unity
`MatchFlowCoordinator`. The repository also has the M22 `MatchSessionCoordinator`
domain service for a two-innings match, but the existing scene coordinator has not
yet been converted to drive both innings. This increment adds an explicit adapter
that can be driven by the authoritative match-session lifecycle without treating a
score reset as proof of a new innings.

## Integration contract

1. Configure `M34FieldingPhaseInningsBridge` with the selected, validated
   `IPLSeasonRuleProfile` and the match overs.
2. Call `BeginInnings(1)` only when the first innings actually starts.
3. After each accepted delivery, call `UpdateLegalBalls(1, score.legalBalls)`
   with the authoritative legal-ball count from that innings.
4. Call `CompleteInnings(1)` only after the innings is complete and closed.
5. After the innings break, call `BeginInnings(2)`; this resets the phase schedule
   to the start of the second innings.
6. Forward accepted second-innings legal-ball progress with innings number 2 and
   close it with `CompleteInnings(2)`.

The bridge rejects skipped/repeated innings starts, stale innings IDs, regressing
ball counts, and progress beyond the configured innings length. The phase ID includes
the innings number so downstream diagnostics can distinguish both powerplays.

## Scope and limitations

- This is an explicit integration seam, not yet wired into the generated M33 graybox
  scene or the live `MatchFlowCoordinator`.
- The existing M22 `MatchSessionCoordinator` remains the authoritative reusable
  two-innings domain service; this bridge does not create another scoring engine.
- It does not add second-innings player selection, bowling rotation, target HUD,
  innings-break UI, or a resumable in-progress checkpoint.
- The profile still must be selected and validated by the match setup flow; no
  default/custom-format rule values are invented.

## Tests and validation

Four EditMode tests cover profile compatibility, powerplay reset between innings,
stale/regressing progress, and invalid innings/progress transitions. They are authored
but have not been executed in Unity. Unity compilation, PlayMode validation, generated
scene inspection, Android ARM64 build, airplane-mode validation, and device profiling
remain pending.
