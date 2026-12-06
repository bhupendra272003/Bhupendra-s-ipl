# M27 — Repeated Super Over and tie resolution

## Rules implemented
- Each Super Over innings is one over of six legal balls, ending earlier when two wickets fall.
- Wides and no-balls do not consume the six legal-ball quota; their penalty and run totals are included.
- The team that batted second in regulation bats first in the initial Super Over.
- If a Super Over is tied, another round starts with the team that batted second in the previous Super Over batting first.
- Each side nominates exactly three batters and one bowler from its match roster.
- A batter dismissed in any earlier Super Over is ineligible to bat in later rounds.
- A bowler who bowled in the immediately previous Super Over cannot bowl in the next round.
- Each team reuses the ball it selected for its bowling over in subsequent rounds.
- Each team bowls from the opposite end in the next Super Over round.
- The series repeats until one team wins or the series is abandoned.
- A completed or abandoned series snapshot is attached to MatchResult and stored on the tournament fixture.
- League matches with equal regulation scores cannot be finalized as a tie until the Super Over series is abandoned. An abandoned series leaves the match tied and awards one point each; a completed series awards two points to its winner.
- A playoff match with an abandoned Super Over can be resolved by the higher league-table position, and the fixture records that fallback.

## Integration
- MatchSessionCoordinator.ResolveTieWithSuperOver attaches a completed or abandoned series to a regulation tie.
- TournamentService.RecordLeagueResult validates the Super Over state and uses its winner for points when completed.
- TournamentService.RecordPlayoffResult accepts a Super Over winner.
- TournamentService.ResolvePlayoffByLeaguePosition requires an abandoned series for the same two playoff teams.
- TournamentTextFormatter identifies Super Over winners, abandoned tied matches and league-position playoff fallbacks.

## IPL 2026 official reference
The implementation is based on Appendix F of the official IPL 2026 Match Playing Conditions:
https://documents.iplt20.com/bcci/documents/1775736835406_TATA_IPL_2026_Match_Playing_Conditions.pdf

Relevant clauses include: one over per side and two wickets end an innings; regulation second-batting team bats first; subsequent Super Overs reverse the batting order; dismissed batters cannot return; previous-round bowlers cannot bowl again; selected balls are reused; bowling ends reverse; repeated Super Overs continue until a winner; and a playoff tie/no-result falls back to the higher league position if a Super Over cannot be completed.

## Not yet modeled
- The 5-minute intervals, match-referee time limits and exceptional abandonment cut-offs are not simulated.
- The selected ball and bowling end are IDs supplied by the match/presentation layer; there is no ball-selection UI or end-selection UI yet.
- The series accepts adjudicated DeliveryOutcome events. It does not implement the full umpire, DRS, replay, penalty-time or fielding-restriction experience inside the Super Over.
- Mid-Super-Over save/resume is not implemented. Completed/abandoned series snapshots are persisted with the final match result.
- No scene/prefab integration or Android profiling has been performed.

## Regression tests authored
- Regulation second-batting team starts the Super Over.
- Six legal balls, wides/no-balls, two-wicket early completion and target chase.
- Tied round reverses batting order.
- Dismissed batter and previous bowler restrictions, ball reuse and opposite-end rule.
- Match result attachment for completed and abandoned Super Overs.
- League points for Super Over winner and abandoned tie.
- Playoff Super Over winner advancement and higher-table-position fallback.
- Snapshot persistence and cross-team player-ID validation.

## Validation
Static source review and tests authored only. Unity compilation, EditMode/PlayMode execution, full scene integration, Android build and device testing have not been run.

## M27 audit correction — league table ordering
The earlier tournament implementation sorted equal-points teams by NRR before wins. The IPL 2026 playing conditions specify this order: points, wins, NRR, wickets taken per fair balls bowled, then drawing lots. The standings model now tracks wickets taken and fair balls bowled from regulation innings and compares wins before NRR, then wicket rate. The final deterministic team-ID fallback is a game reproducibility choice rather than an official IPL tie-break.


## Final M27 hardening pass
- Abandoning a Super Over mid-innings now preserves the partial score, legal balls, wickets, dismissed batters and round nominations in the attached series snapshot. This is a final audit record, not a resumable in-progress save.
- Tournament fixtures and fixture collections are defensive copies; external UI code cannot mutate internal tournament state.
- Playoff generation now requires ten teams, ten standings and all 90 league fixtures to be completed/no-result; empty snapshots fail with a clear InvalidOperationException.
- Dashboard now provides a fixture selector and selected-fixture detail event, and its playoff button stays disabled for empty/incomplete schedules.
- Corrected points-table tie-break order to points, wins, NRR, wickets per fair ball; the dashboard also displays the wicket-rate metric.
