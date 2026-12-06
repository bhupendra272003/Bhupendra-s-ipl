# M23 — Offline tournament engine

## Included
- Creates a ten-team double round-robin league with 90 fixtures (each pairing is played home and away).
- Records completed match results and no-results without allowing a fixture to be recorded twice.
- Maintains played, won, lost, tied, no-result, points and aggregate NRR inputs.
- Uses the full innings quota for NRR when a side is all out, while using actual legal balls for a completed chase.
- Sorts the table by points, NRR, wins and stable team ID.
- Generates the top-four playoff bracket: Qualifier 1, Eliminator, Qualifier 2 and Final.
- Advances winners/losers through the playoff bracket and stores the champion.
- Exports/imports a versioned tournament snapshot. CareerSave already carries a TournamentSnapshot and CareerSaveService validates and normalizes it during save/load.
- MatchResult now exposes both innings' legal balls and all-out state for the tournament NRR calculation.

## Regression tests authored
- 90-fixture home/away schedule and 45 unique pairings.
- Points table and NRR updates.
- Full-quota NRR treatment for all-out innings.
- Playoff generation guard.
- Q1/Eliminator/Q2/Final team progression and champion.
- Snapshot round trip and duplicate fixture rejection.
- Rejects a result whose winner contradicts the innings scores.

## Known boundaries
- Fixture dates, venue allocation, travel/rest scheduling and season-specific schedule exceptions are not included.
- A playoff tie must be resolved by the match layer (for example, Super Over) before the playoff result is recorded.
- NRR inputs assume the result provider supplies accurate legal-ball counts and all-out flags; DLS-adjusted NRR edge cases are not yet modeled.
- The service is a domain layer. A full tournament calendar/points-table/playoff UI and wiring from the match scene remain future work.

## Validation
Static source review and authored tests only. Unity compilation, EditMode/PlayMode execution, full match-scene integration, Android build and device profiling have not been run.

## Later rules correction (M27)
The standings comparator was corrected to match the IPL 2026 tie-break sequence: points, wins, net run rate, then wickets taken per fair balls bowled. A deterministic team-ID fallback is used instead of a literal draw if all published criteria remain equal. Unresolved matches tied after an abandoned Super Over process award one point each and are excluded from NRR. See M27_SUPER_OVER_ENGINE.md.
