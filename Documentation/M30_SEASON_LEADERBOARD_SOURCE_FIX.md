# M30 — Season leaderboard source correction

## Bug found
The existing PlayerLeaderboardPanel read MatchFlowCoordinator.Performance. That object is a scene-local ledger created by the single-innings prototype, so a career-wide leaderboard could show only the current scene/match rather than the shared season ledger saved in CareerSave.

## Fix
- Adds Configure(PlayerPerformanceLedger, teamIds) and SetSeasonLedger entry points.
- The panel now prefers an explicitly injected shared season ledger and only falls back to MatchFlowCoordinator.Performance for legacy scenes.
- Season-wide totals continue to aggregate players across franchise transfers through PlayerPerformanceLedger.GetLeaderboard.
- Normalizes the franchise filter list by trimming values, removing blanks and eliminating duplicates case-insensitively.
- Shows a clear setup message if neither a season ledger nor legacy match-flow source is assigned.

## Integration
After restoring CareerSave.seasonPerformance with PlayerPerformanceLedger.FromSnapshot, pass that single season ledger to PlayerLeaderboardPanel.Configure. Call Refresh after a match result or season ledger update. The current MatchFlowCoordinator event remains a legacy refresh trigger.

## Tests authored
- Uses an injected shared season ledger with no MatchFlowCoordinator reference.
- Displays the season Orange Cap leader.
- Normalizes duplicate/blank team filters.
- Missing ledger shows a clear setup message.

## Validation
Static source review and test authoring only. Unity compilation, EditMode/PlayMode execution, scene wiring, Android build and device tests have not been run.