# M31 — Maiden-over performance statistics

## Bug found
The performance model contained a maidens field and displayed it in bowling records, but no match-scoring path ever incremented it. As a result, season bowling statistics and awards could under-report maiden overs.

## Fix
- Adds a verified completed-over ledger operation.
- Awards a maiden only when the over has exactly six legal balls and the bowler conceded zero runs.
- Wide/no-ball penalties count as bowler-conceded runs; byes/leg-byes remain excluded through DeliveryOutcome.BowlerConcededRuns.
- Uses a stable over ID to prevent duplicate maiden credits.
- Persists completed-over IDs in performance snapshot version 3; older version 1/2 snapshots migrate with an empty over-ID history.
- MatchSessionCoordinator tracks bowler continuity, legal balls and bowler-conceded runs for each over and registers completed overs.
- The legacy MatchFlowCoordinator prototype also registers completed overs after six legal balls.

## Tests authored
- Six legal dot balls award one maiden in season and match history.
- A completed over with bowler-conceded runs is not a maiden.
- An incomplete over cannot be marked as a maiden.
- Duplicate over events do not double-count.
- Maiden-over deduplication survives snapshot export/import.
- MatchSessionCoordinator prevents a bowler changing before an over is complete.

## Validation
Static source review and test authoring only. Unity compilation, EditMode/PlayMode execution, match scene integration, Android build and device testing have not been run.