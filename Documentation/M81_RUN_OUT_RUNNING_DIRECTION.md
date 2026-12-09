# M81 — Run-out batter attribution by running direction

## Finding
During an active run, the batter occupying the striker slot runs toward the non-striker end, while the non-striker runs toward the striker end. The previous run-out service chose the batter at risk by matching wicket end to batting slot, which reversed the moving batter identity.

## Changes
- Resolve the runner at risk from the attacked end and the active run direction.
- At the striker end, check the non-striker running toward it; at the non-striker end, check the striker running toward it.
- Use the latest timestamped grounding evidence at the attacked end, so a later leave-crease event can supersede an earlier safe-grounding event.
- Preserve current-slot mapping outside an active running attempt.
- Add regression tests for both ends, the second run after strike rotation, a batter remaining safe, and a batter leaving the crease after earlier grounding.

## Authority boundary
The change only selects which batter identity is evaluated against existing timestamped crease and wicket-break evidence. It does not create wicket evidence, award runs, bypass match-flow adjudication or alter scoring.

## Validation
- Production source updated and re-fetched from the M81 branch.
- EditMode tests authored but not executed in Unity.
- Unity compilation, EditMode/PlayMode execution, complete 5/10/20-over regression and Android ARM64 build remain pending.
