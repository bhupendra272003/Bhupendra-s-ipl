# M18 — Player Performance and Leaderboards

## Tournament rankings
Orange Cap (runs), Purple Cap (bowler-credited wickets), most fours, most sixes, best strike rate, best batting average, best economy, best bowling figures, most catches, most run-outs, most stumpings and top fielder.

## Team-wise rankings
Each record is keyed by player and franchise. GetLeaderboard(category, teamId) returns a franchise-only table; omitting teamId returns tournament-wide rankings.

## Calculations and qualification
- Strike rate = runs × 100 / balls faced.
- Batting average = runs / dismissals.
- Economy = bowler-conceded runs × 6 / legal balls bowled.
- Bowling average = conceded runs / wickets.
- Bowling strike rate = legal balls / wickets.
- Best bowling figures sort by wickets first, then fewer runs conceded.
- Best strike rate and average default to at least 10 balls faced.
- Best economy and figures default to at least 12 legal balls.
- Wides do not count as balls faced or legal balls; no-balls count as balls faced but not legal balls.
- Top fielder impact: 2 points per catch, run-out or stumping, 1 per recorded assist.

## Match history and fielding
Per-match batting, bowling and fielding rows are retained. Adjudication evidence carries fielderId and assistFielderId into the official delivery outcome.

## Limitations
This is an in-memory foundation, not yet durable career-save/tournament-season storage or a completed leaderboard UI. Current match flow is a one-innings prototype. Maidens, non-wicket catches, dropped catches, run-out assists, boundary saves and fielder run-saving are not auto-detected. Fielder IDs must be supplied by gameplay/umpire evidence. Unity compilation, EditMode execution and Android validation have not been run.
