# M25 — Tournament dashboard UI controller

## Included
- Adds a Unity uGUI presentation controller for the offline tournament domain service.
- Renders the points table with played, won, lost, tied, no-result, points and net run rate.
- Filters fixtures by all, upcoming, completed/no-result and playoff categories.
- Displays a selected fixture's stage, status, score and winner.
- Displays Qualifier 1, Eliminator, Qualifier 2 and Final progression.
- Displays the champion once the Final is recorded.
- Emits a defensive-copy fixture selection event for the match launcher or fixture detail panel.
- Refreshes from the current TournamentService snapshot; no network or remote schedule is required.

## Scene setup
1. Create a Canvas panel with Text elements for points table, fixture list, selected fixture, playoff bracket and champion.
2. Add two legacy uGUI Dropdowns: fixture filter and fixture selector.
3. Add a Refresh Button.
4. Attach TournamentDashboardPanel and assign all serialized references.
5. Call Configure(tournamentService) when loading the career's TournamentSnapshot.
6. Subscribe to FixtureSelected to open the selected match setup or fixture details.
7. Call RefreshDashboard after a match result, no-result or playoff result has been saved.

## Filters
- All fixtures: league and playoff fixtures.
- Upcoming: scheduled league fixtures.
- Completed: completed and no-result fixtures.
- Playoffs: Qualifier 1, Eliminator, Qualifier 2 and Final.

## Regression tests authored
- Initial ten-team dashboard rendering and 90 league fixture options.
- Fixture selection event.
- Empty completed-filter state before any match result.

## Boundaries
- This is a UI controller, not a generated Canvas prefab or completed scene.
- Fixture dates, venue/travel scheduling and season-specific schedule presentation remain separate.
- The dashboard expects a loaded TournamentService; career save/load ownership is handled by the persistence layer.

## Validation
Static source review and tests authored only. Unity compilation, EditMode/PlayMode execution, actual Canvas wiring, Android build and device testing have not been run.