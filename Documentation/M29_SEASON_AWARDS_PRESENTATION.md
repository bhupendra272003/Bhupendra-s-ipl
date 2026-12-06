# M29 — Season awards presentation

## Included
- Extends PlayerAwardsPanel with Orange Cap and Purple Cap leaderboard winners.
- Presents Player of the Tournament, Most Valuable Player, Orange Cap, Purple Cap and Emerging Player from the shared season ledger.
- Preserves Player of the Match presentation from a match-specific ledger/history.
- Supports manual Player of the Tournament, MVP and Emerging Player overrides through the existing award engine.
- Requires the selected season's Emerging Player eligibility predicate from the caller; it does not guess age/cap rules.
- Shows a pending-data message when a category has no qualified player record.

## Scene setup
1. Add Text controls for Player of the Match, Player of the Tournament, MVP, Orange Cap, Purple Cap and Emerging Player.
2. Assign the six Text references on PlayerAwardsPanel.
3. After the final match, call PresentSeasonAwards with the career's restored season PlayerPerformanceLedger.
4. Pass the season-specific Emerging Player eligibility predicate from the active rules profile.
5. Call PresentPlayerOfTheMatch with the match ledger and match ID at each match result screen.

## Boundaries
- Award scores are game-defined suggestions, not official IPL award formulas.
- Emerging Player eligibility must be provided by the selected season profile.
- Orange/Purple Cap use the existing performance leaderboard tie-breakers.
- Award presentation does not persist manual overrides as career data yet.

## Tests authored
- Season awards populate Orange Cap, Purple Cap, Player of the Tournament, MVP and Emerging Player labels.
- Emerging Player remains pending when no season eligibility rule is supplied.

## Validation
Static source review and test authoring only. Unity compilation, EditMode/PlayMode execution, scene wiring, Android build and device testing have not been run.