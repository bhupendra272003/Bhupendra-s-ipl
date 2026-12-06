# M20 — Season persistence and Impact Player selection

## Included
- Versioned, Unity-serializable performance-ledger snapshots preserve season totals, per-match rows, active innings participation and bowler tracking state.
- Career save schema advances to version 2. Existing schema-1 careers migrate in memory with an empty season ledger; the next save writes schema 2.
- Player statistics remain separated by player/team for franchise history while tournament aggregation combines a player’s totals across transfers.
- Impact Player uGUI selection controller lists nominated, unused substitutes and current XI replacement candidates, validates the selected season rules and emits a successful substitution event for the live lineup owner.
- Profile loading rethrows newer-schema errors instead of trying to recover an older backup over a newer save.
- Delivery adjudication now keeps a no-ball penalty separate from bye/leg-bye classification, so the penalty is added to the innings while bye/leg-bye runs are not charged to the bowler; no-ball legal-ball and leaderboard accounting follow the combined outcome.

## Integration contract
The Impact Player panel updates the authoritative ImpactPlayerTeamState through ImpactPlayerSubstitutionService.Apply. A scene match/lineup owner must subscribe to SubstitutionApplied and replace active player references, fielding slots and batter/bowler eligibility. The controller does not silently mutate MatchFlowCoordinator because the current prototype has no full XI/bench lineup owner and only runs one innings.

## Tests authored
- Snapshot round-trip with a player transferring between franchises.
- Career JSON save/load retains season stats and award eligibility.
- Duplicate player/team rows are rejected to avoid double counting.
- Schema 1 career migration retains franchise data and initializes an empty stats snapshot.
- No-ball byes and no-ball boundary byes add the penalty run without charging bye runs to the bowler.
- No-ball byes are included in the bowler no-ball count and excluded from legal-ball totals.

## Validation
Static source review only. Unity compilation, EditMode tests, PlayMode tests, scene wiring, Android build and device testing have not been run.