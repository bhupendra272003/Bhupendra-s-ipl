# M25 — Offline tournament hub UI

## Included
- Adds a local Unity uGUI tournament hub presenter.
- Renders the current ten-team points table with played, wins, losses, no-results, NRR and points.
- Renders all league and playoff fixtures in a selectable local dropdown.
- Displays fixture stage, teams, match status, scores and winner when available.
- Emits a FixtureSelected event so the match launcher can open the selected fixture.
- Enables playoff generation only after all 90 league fixtures are initialized and completed or marked no-result.
- The domain service rejects playoff generation from empty, partial or malformed tournament snapshots; the UI keeps the action disabled for these states.
- Calls the domain TournamentService to generate the Qualifier 1, Eliminator, Qualifier 2 and Final bracket.
- Displays the champion after the Final result is recorded.
- Keeps the tournament data in the domain service; the UI does not own a duplicate points table or fixture state.

## Scene setup
1. Add a Canvas panel with ten Text rows for the standings.
2. Add a legacy uGUI Dropdown for fixtures, plus Text elements for fixture details, tournament status and champion.
3. Add a Button for playoff generation.
4. Attach TournamentHubPanel and assign the serialized fields.
5. Call Configure with the career's TournamentService instance.
6. Subscribe to FixtureSelected from the match launcher. Launch the selected fixture, record the result through TournamentService, then call Refresh.
7. Subscribe to PlayoffsGenerated if the season flow needs to animate or navigate to the playoff bracket.

## Boundaries
- Fixture dates, start times, venue allocation, travel/rest scheduling and actual IPL season-specific fixture ordering are not generated here.
- The UI does not simulate matches or record scores; the match/session layer remains the source of MatchResult.
- The presenter uses legacy uGUI Text and Dropdown for compatibility with the existing presentation layer.
- No Unity scene or prefab was authored in this milestone.

## Tests authored
- Renders the initial points table and 90 league fixtures.
- Selecting a fixture raises the fixture ID event and updates details.
- Unconfigured tournament data keeps playoff generation disabled.

## Validation
Static source review and test authoring only. Unity compilation, EditMode/PlayMode execution, scene wiring, Android build, device interaction and offline verification have not been run.