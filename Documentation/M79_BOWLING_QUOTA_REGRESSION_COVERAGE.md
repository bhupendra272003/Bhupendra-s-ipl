# M79 — Bowling quota regression coverage

## Scope
The shared BowlingRules service already defines the approved maximum per-bowler quotas. M79 adds direct regression coverage so the 5-, 10- and 20-over formats cannot silently drift.

## Expected limits
- 5-over match: 1 over per bowler.
- 10-over match: 2 overs per bowler.
- 20-over match: 4 overs per bowler.

## Tests added
- Exact maximum quota for each supported format.
- Starting an over immediately below and at the quota boundary.
- Rejection of negative completed-over counts and unsupported match formats.
- Exception behavior when a bowler attempts to start another over after reaching the limit.

## Validation
- Tests authored against the shared BowlingRules authority used by match flow and CPU substitutions.
- Tests have not been executed in Unity.
- Unity compilation, EditMode/PlayMode execution, full match regressions and Android ARM64 build remain pending.
- This PR is stacked on M78 and must remain draft until validation passes.
