# M27 — Super Over and tie resolution

## IPL 2026 rules represented
Research basis: IPL 2026 Match Playing Conditions, Appendix F (effective 1 March 2026), and clauses 16.3, 16.10, 16.11 and 16.12. Official PDF: https://documents.iplt20.com/bcci/documents/1775736835406_TATA_IPL_2026_Match_Playing_Conditions.pdf

- The team that batted second in the regulation match bats first in the first Super Over.
- Each team faces up to six legal balls; two wickets end that innings early.
- The higher Super Over score wins, regardless of wickets lost.
- A tied Super Over repeats until a winner is found; the engine has no fixed round cap.
- In each subsequent Super Over, the team that batted second in the previous Super Over bats first.
- A team reuses the ball it selected for the previous Super Over.
- Each fielding team bowls from the opposite end to its previous Super Over.
- A batter dismissed in any previous Super Over cannot bat in the next one.
- A bowler who bowled the previous Super Over cannot bowl the next one.
- Only players nominated for the regulation match can participate.
- Each team has one unsuccessful review in each Super Over innings.
- If a Super Over sequence is abandoned before completion, the match remains tied. For a playoff, the higher league-table team advances when a Super Over cannot be completed.

## Implemented
- SuperOverCoordinator accepts only adjudicated DeliveryOutcome values; it does not simulate ball physics or umpire decisions.
- Supports nominated three-batter lists, one nominated bowler, selected ball and bowling end per team.
- Tracks legal balls, total runs, wickets, target chase, active striker/non-striker, next batter selection and unsuccessful reviews.
- Wide/no-ball deliveries add their runs but do not consume a legal ball.
- Supports repeated rounds with batting-order alternation, cumulative dismissed-batter ineligibility, previous-bowler exclusion, ball reuse and opposite bowling end.
- Stores per-round snapshots and partial innings if the Super Over process is abandoned.
- Applies a Super Over winner/abandonment to an unresolved tied MatchResult.
- MatchSessionCoordinator.StartSuperOver and FinalizeSuperOver connect the tie-break to the two-innings match lifecycle.
- TournamentService awards two league points to a Super Over winner, one point each if the process is abandoned, excludes unresolved tied matches from NRR, and advances the higher league-table team if a playoff Super Over is abandoned.

## League table tie-break correction
Review found the previous standings comparator used NRR before wins. IPL 2026 clause 16.10.2 orders equal-points teams by:
1. Most wins
2. Higher net run rate
3. Higher wickets taken per fair balls bowled
4. Drawing lots if still equal

The tournament engine now follows the first three criteria and uses a stable team-ID fallback for deterministic offline saves in place of a literal draw. TournamentStanding stores wickets taken and fair balls bowled for the third criterion. Unresolved tied matches do not add NRR inputs.

## Scene integration still required
- Match scene must route each adjudicated Super Over delivery to SuperOverCoordinator.RecordDelivery and call SetNextBatter after a wicket.
- Match UI must present three nominated batters, one bowler, ball selection, bowling end, review status and the next-round nomination screen.
- The match referee/time-window decision for abandoning a Super Over sequence remains an explicit game/session decision; no wall-clock or weather scheduler is implemented.
- DLS tie handling, detailed field restrictions, penalty-time carry-forward, umpire end placement and five/ten-minute interval timers are not yet modeled.
- Tournament result owner must call TournamentService.RecordLeagueResult or RecordPlayoffResult with the finalized result.

## Regression tests authored
- Regulation second-innings team bats first in Super Over 1.
- Six legal balls, target reached early, and two-wicket innings completion.
- Wicket replacement and active striker slot.
- Wide/no-ball legal-ball accounting and review limits.
- Repeated tied Super Over order, dismissed-batter exclusion, bowler exclusion, ball reuse and opposite end.
- Mid-round abandonment preserves partial score and does not duplicate a completed round.
- MatchSessionCoordinator integration and finalized Super Over result.
- League points, NRR exclusion for unresolved ties, playoff higher-table fallback and official table tie-break order.

## Validation
Static source review and tests authored only. Unity compilation, EditMode/PlayMode execution, full scene wiring, Android build and device testing have not been run.