# M27 — Tournament career autosave

## Included
- Adds a disposable persistence bridge between TournamentMatchResultCoordinator and CareerSaveService.
- Subscribes to FixtureResultRecorded and writes the current TournamentSnapshot into the active CareerSave.
- Uses the existing local JSON career slot with backup/validation behavior; no network, cloud or remote storage.
- Exposes TrySaveNow for explicit saves and retry after a disk failure.
- M28 extension: optionally accepts the shared season PlayerPerformanceLedger and persists its versioned snapshot alongside the tournament snapshot, keeping awards/leaderboards recoverable across app restarts.
- Reports LastSaveSucceeded, LastSaveError and LastSavedUtcTicks, plus SaveSucceeded/SaveFailed events.
- Catches persistence exceptions and reports failure without claiming that disk save succeeded.
- Unsubscribes cleanly on Dispose.

## Intended flow
1. Load or create the active CareerSave.
2. Restore TournamentService from career.tournament, or create a new season.
3. Create TournamentMatchResultCoordinator for that TournamentService.
4. Create TournamentCareerAutosaveBridge with CareerSaveService, CareerSave, TournamentService and the match result coordinator.
5. Each completed league/playoff result or league no-result updates TournamentService and triggers a local career autosave.
6. On app resume or next launch, restore TournamentService from the saved career.tournament snapshot.
7. Call TrySaveNow for explicit save points or after a reported save failure.

## Boundaries
- The bridge persists tournament data only. PlayerPerformanceLedger, franchise finance, injuries and staff changes remain owned by their respective save workflows.
- A failed save does not roll back a match already recorded in memory. The failure is exposed for UI messaging and a later retry.
- SaveSucceeded listener exceptions are not misreported as disk-write failures.
- The bridge is a domain service and is not automatically instantiated by a Unity scene.

## Tests authored
- Completed match fixture is persisted and restored with points.
- League no-result is persisted and restored.
- Invalid career data produces a visible save failure and preserves the prior valid disk slot.
- Disposing the bridge stops automatic persistence.

## Validation
Static source review and test authoring only. Unity compilation, EditMode/PlayMode execution, actual app lifecycle wiring, Android build and device power-loss testing have not been run.