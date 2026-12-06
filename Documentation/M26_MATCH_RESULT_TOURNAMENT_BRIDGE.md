# M26 — Match result to tournament bridge

## Included
- Adds a domain coordinator that binds one selected tournament fixture to a unique MatchSessionCoordinator match ID.
- Requires a scheduled fixture with both teams resolved before a match can begin.
- Requires the completed MatchResult.matchId to match the active session ID before recording.
- Routes league results to points/NRR accounting and playoff results to bracket progression.
- Supports league no-results and awards the configured one point to each side through TournamentService.
- Clears the active fixture/session after a successful result so stale results cannot be applied twice.
- Leaves a rejected playoff tie active and unrecorded until the match layer resolves the tie (for example, with a Super Over).
- Emits FixtureResultRecorded after the authoritative tournament service records the result.

## Intended flow
1. The TournamentHubPanel emits FixtureSelected with the fixture ID.
2. The match launcher obtains the fixture via TournamentService.GetFixture.
3. Create a MatchSessionCoordinator with a unique match ID and the fixture's two teams.
4. Call TournamentMatchResultCoordinator.BeginMatch(fixtureId, matchId).
5. Run the match and obtain MatchSessionCoordinator.Result after both innings close.
6. Pass that MatchResult to RecordResult. It is rejected if its match ID, teams, format, figures or winner do not match the fixture.
7. Refresh TournamentHubPanel after FixtureResultRecorded.
8. If a league fixture is abandoned, select it and call RecordNoResult instead.

## Boundaries
- The bridge does not launch a Unity scene or instantiate the match coordinator itself.
- Fixture scheduling dates, venue allocation, travel/rest and rain interruption/DLS calculations are not implemented.
- Playoff ties must be resolved by the match rules layer before the bracket can advance.
- Tournament snapshot persistence remains owned by CareerSave/CareerSaveService; caller should save the career after result recording.

## Regression tests authored
- Valid completed result updates league points and clears active session.
- Stale/mismatched match IDs are rejected without mutating the fixture.
- League no-result awards one point to both teams.
- Result cannot be recorded before fixture selection and match binding.
- Completed fixture cannot be selected again.
- Playoff tie remains unrecorded until resolved.

## Validation
Static source review and test authoring only. Unity compilation, EditMode/PlayMode execution, scene integration, Android build and device tests have not been run.