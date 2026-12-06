# M26 — Offline tournament dashboard

## Included
- Adds a reusable formatter for standings, 90 league fixtures, no-results and playoff bracket status.
- Adds a uGUI TournamentDashboardPanel with title, points table, fixture list, playoff bracket, champion and status labels.
- The Generate Playoffs button stays disabled until every league fixture is completed or marked no-result.
- Exposes RecordLeagueResult, RecordNoResult and RecordPlayoffResult for the match/session owner to call after a match is finalized.
- Emits TournamentChanged with a defensive TournamentSnapshot after each result or playoff generation so a career owner can persist it.
- Uses the existing offline TournamentService; no remote schedule, network service or online account is required.
- Adds formatter tests for standings, fixtures, no-result status, playoff progression and champion display.

## Scene setup
1. Add a Canvas with Text labels for season title, points table, fixture list, playoff bracket, champion and status.
2. Add a Button labelled Generate Playoffs.
3. Attach TournamentDashboardPanel and assign the serialized fields.
4. Create/restore a TournamentService from the career's saved TournamentSnapshot, then call Bind(service).
5. After MatchSessionCoordinator or the match result layer finalizes a fixture, call RecordLeagueResult or RecordPlayoffResult. Call RecordNoResult only when the fixture is officially abandoned without a result.
6. Subscribe to TournamentChanged and persist the supplied snapshot into CareerSave.tournament using CareerTournamentService / CareerSaveService.
7. Put fixtureListText inside a ScrollRect content area; the panel does not create or size the ScrollRect automatically.

## Current limitations
- Fixture dates, match start times, venues, travel/rest constraints and official season-specific fixture exceptions are not scheduled.
- The dashboard lists the generated round-robin order and playoffs; it does not yet render a graphical bracket or calendar.
- The match scene still needs to call the panel's result methods. The dashboard does not independently simulate matches.
- Tied matches must be resolved by the match layer (Super Over) before being treated as a final result. DLS-adjusted NRR edge cases are not implemented.
- Award screens are separate and still need a season-end flow to present Player of the Tournament, MVP and Emerging Player.
- UI scene/prefab wiring and Android layout validation remain pending.

## Validation
Static source review and tests authored only. Unity compilation, EditMode/PlayMode execution, scene/prefab wiring, Android build and device profiling have not been run.

## Dashboard review improvements included in M27
- Added a fixture dropdown that emits a defensive fixture snapshot and displays selected fixture stage, status, score and winner.
- Dashboard listener binding is idempotent and refreshes cleanly when a different career tournament is bound.
- The Generate Playoffs button now requires exactly ten teams, ten standings and all 90 league fixtures to exist and be finalized.
- TournamentService.Fixtures now returns defensive copies; callers cannot mutate internal fixture state through the read-only collection.
- TournamentService.GeneratePlayoffs now rejects empty/incomplete snapshots with a clear InvalidOperationException instead of indexing an empty points table.
- Added dashboard tests for 90 fixtures, fixture selection and empty tournament safety.
