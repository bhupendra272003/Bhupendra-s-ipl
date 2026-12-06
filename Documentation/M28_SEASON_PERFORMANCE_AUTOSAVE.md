# M28 — Season performance ledger persistence

## Included
- Extends the tournament career autosave bridge with an optional shared PlayerPerformanceLedger.
- After a fixture result/no-result event, stores both TournamentSnapshot and PlayerPerformanceLedgerSnapshot in the active CareerSave.
- Existing four-argument constructor remains source-compatible; callers that do not supply a ledger retain their previous behavior.
- Uses PlayerPerformanceLedger.ExportSnapshot and CareerSaveService validation/migration on save/load.
- Keeps cross-franchise season totals and per-match history available for Orange Cap, Purple Cap, MVP and season award calculations after app restart.

## Integration
Create one PlayerPerformanceLedger per career season and pass the same instance to each MatchSessionCoordinator and TournamentCareerAutosaveBridge. The match session should close both innings before recording the tournament result. After each result, the autosave bridge writes both snapshots. On load, restore the ledger using PlayerPerformanceLedger.FromSnapshot(career.seasonPerformance).

## Important boundary
The bridge persists the ledger supplied to it; it does not create a second ledger or merge unrelated ledgers. All match sessions in a season must share the same season ledger instance. Existing career saves with no seasonPerformance snapshot continue to migrate through CareerSaveService.

## Tests authored
- Shared season ledger is saved together with the tournament result.
- Reloaded career restores the per-match batter history and not-out statistic.

## Validation
Static source review and test authoring only. Unity compilation, EditMode/PlayMode execution, app lifecycle wiring, Android build and device testing have not been run.