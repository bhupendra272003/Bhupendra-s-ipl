# M22 — Two-innings match session and career season-stat bridge

## Included
- Adds a deterministic match-session lifecycle for first innings, innings break, second innings and completed result.
- Uses the existing authoritative InningsScoringEngine for both innings; the second innings receives a target of first-innings score + 1.
- Reuses one PlayerPerformanceLedger across both innings and accepts an existing career season ledger so tournament stats aggregate across matches and franchise transfers.
- Adds CareerSeasonPerformanceService to restore and persist the career-wide ledger through CareerSaveService.
- Exposes a result object for win by runs, win by wickets or tie.

## Integration contract
The scene-level MatchFlowCoordinator must call RegisterDelivery only after umpire adjudication and pass the active non-striker ID. When the current scoring engine completes, the scene must call CloseInnings with the active batter IDs, show an innings break, then call StartSecondInnings. After the second innings closes, persist Performance through CareerSeasonPerformanceService.Persist.

This is a reusable match-session domain service, not a claim that the existing one-innings MonoBehaviour scene has already been converted or wired. It does not yet implement toss UI, Super Over resolution, DLS, full scorecards, or tournament fixture progression.

## Tests
- Second innings target and winner-by-wickets calculation.
- First innings winner-by-runs calculation and tied result.
- Shared performance ledger retains both innings and career season aggregation.

## Validation
Source-level review only. Unity compilation, EditMode/PlayMode tests, scene integration, Android build and device tests have not been run.
