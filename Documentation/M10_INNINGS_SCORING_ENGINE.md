# M10 — Innings Scoring Engine

## Purpose
M10 introduces the authoritative, deterministic scoring layer between the physics/presentation prototypes and the future full match controller. Physics must report an adjudicated `DeliveryOutcome`; it must never write to the scoreboard directly.

## Implemented
- Batter runs, extras, automatic one-run wide/no-ball penalties and total innings runs.
- Legal-ball accounting: wides and no-balls do not advance the innings or bowler legal-ball quota; byes and leg-byes do.
- Batter balls faced: wides are excluded; no-balls, byes and leg-byes count.
- Bowler conceded runs: byes and leg-byes are not charged; wide/no-ball penalties and other extras are.
- Bowler legal-ball quota uses the shared `BowlingRules` policy (5 overs = 6 legal balls, 10 = 12, 20 = 24).
- Wicket count and bowler wicket credit (run-outs and retired-outs are not credited to bowler).
- Innings completion on target reached, all out or allotted legal balls.
- Read-only-by-convention score snapshot and score/innings-completed events.
- EditMode tests for core scoring scenarios.

## Scene integration contract
1. Physics/contact/fielding detects what happened; a future adjudicator converts it into a `DeliveryOutcome`.
2. Populate striker ID, bowler ID, batter runs, extra type/runs and wicket details.
3. Call `InningsScoringEngine.RegisterDelivery(outcome)` exactly once per completed delivery.
4. Subscribe to `ScoreChanged` and map the snapshot into `MatchHudState`.
5. Use `InningsCompleted` to trigger innings transition or chase result.

## Important scope boundaries
- This is a scoring foundation, not yet a complete umpire/adjudication system.
- The physics prototype does not yet detect boundaries, catches, run-outs, stumpings or no-ball/wide legality. Those must be implemented before feeding live match outcomes.
- Wicket-kind legality (for example, which dismissals are possible on a no-ball or wide) must be enforced by the future dismissal adjudicator; this engine records the supplied adjudication.
- It does not yet track strike rotation, end changes, partnership, fall-of-wicket, extras breakdown, maiden overs, economy, bowling changes or full scorecard serialization.
- A bowler quota is enforced as a maximum number of legal balls. The future over controller must also enforce one bowler per over and no consecutive overs by the same bowler where the selected ruleset requires it.
- Target semantics: the supplied target is the number of runs required to win (e.g. target 151 means the innings completes at 151).

## Validation status
Source and test code are committed on the feature branch. Unity compilation, EditMode execution, PlayMode integration, real physics adjudication and Android profiling have not been run in this environment.
