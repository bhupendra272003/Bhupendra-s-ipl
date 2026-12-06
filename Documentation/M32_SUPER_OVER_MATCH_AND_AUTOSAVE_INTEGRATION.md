# M32 — Super Over, match result and career autosave integration

## What this milestone connects
- Ports the rules-driven SuperOverSeriesService and its versioned snapshot models into the season/career branch.
- MatchSessionCoordinator.ResolveTieWithSuperOver accepts only a completed regulation tie, checks match ID, both teams and the regulation second-batting team, and attaches the completed/abandoned series snapshot.
- A completed series changes MatchResult to SuperOverWinner; an abandoned series keeps MatchResult as Tie with the abandoned snapshot attached.
- TournamentMatchResultCoordinator validates the active match binding before recording results.
- League ties require an abandoned Super Over snapshot; completed Super Over winners receive two points, abandoned ties receive one point each.
- Playoff ties with an abandoned Super Over use the higher league-table position, and the fixture result event triggers the existing offline tournament/season autosave chain.
- Adds one unsuccessful review per Super Over innings and persists the review count in innings/round snapshots.

## Playoff fallback safety
The coordinator checks the active match ID, the result's tied score, both scheduled teams, overs format, the abandoned series status and a matching series snapshot before calling TournamentService.ResolvePlayoffByLeaguePosition. A stale Super Over from another match cannot advance the bracket.

## Persistence flow
1. MatchSessionCoordinator finishes the regulation innings and creates a tied MatchResult.
2. The match scene runs SuperOverSeriesService using adjudicated DeliveryOutcome records.
3. MatchSessionCoordinator.ResolveTieWithSuperOver attaches the completed or abandoned snapshot.
4. TournamentMatchResultCoordinator records the league/playoff result or resolves an abandoned playoff tie.
5. FixtureResultRecorded triggers TournamentCareerAutosaveBridge, which saves TournamentSnapshot and the shared season PlayerPerformanceLedger together through CareerSaveService.

## Remaining boundaries
- The match scene still owns the Super Over nomination UI, active batter selection, ball/end selection and review UI.
- In-progress Super Over state is not yet automatically checkpointed on every delivery; the current snapshot is attached after the series completes or is abandoned.
- Mid-Super-Over resume after process death is not implemented.
- Unity scene/prefab wiring, Android build and device testing remain pending.

## Regression tests authored
- One unsuccessful review per innings; review count resets for the chase.
- Review count survives Super Over snapshot export and clone.
- Match-bound playoff fallback validates the active match ID and result teams.
- Abandoned playoff fallback emits FixtureResultRecorded and advances the bracket.
- Existing Super Over, points-table, season autosave and maiden-over tests remain in the stacked branch.

## Validation
Static source review and tests authored only. Unity compilation, EditMode/PlayMode execution, scene wiring, Android build and device testing have not been run.