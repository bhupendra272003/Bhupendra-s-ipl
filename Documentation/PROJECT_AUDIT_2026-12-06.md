# IPL LEGENDS — Static Project Audit (2026-12-06)

## Audit scope
This is a static GitHub source/PR review of the existing M1–M19 work and the M20 repair branch. It is not a Unity build report. The review inspected the PR dependency graph and changed-file inventories for PRs #1–#19, and reviewed representative critical source paths for scoring, adjudication, match flow, physics, player performance, awards, Impact Player rules, persistence, stadium generation and commentary.

## Repository and PR state
- Repository: bhupendra272003/Bhupendra-s-ipl
- Default branch: main
- PRs #1–#20 are open draft PRs; none were merged by this work.
- The milestone PRs are stacked. Review and merge in dependency order; do not merge a child before its parent.
- PR #18 remains the independent commentary-settings track. PR #20 is stacked on PR #19.
- M20 PR: https://github.com/bhupendra272003/Bhupendra-s-ipl/pull/20

## Repairs made in M20
1. Added serializable player performance snapshots with deep-copy export/import, preserving team-specific rows, match history and active innings participants/bowlers.
2. Added CareerSave schema v2 and schema-v1 in-memory migration. The next save writes schema v2.
3. Fixed LocalSaveService so a newer profile schema is not treated as corruption eligible for backup fallback.
4. Added an Impact Player picker controller. It validates nominated/unused incoming players and current XI replacement candidates, refreshes eligibility on dropdown changes and emits SubstitutionApplied.
5. Fixed the combined no-ball + bye/leg-bye representation. The no-ball penalty is now independent of the extras type; byes/leg-byes remain excluded from bowler-conceded runs. Legal-ball, no-ball ledger and commentary logic use the combined flag.
6. Added regression tests for season snapshots, career migration, no-ball byes and bowler figures.

## Static review findings and remaining limits

### Match engine
- Bowling quotas are centralized for 5/10/20-over formats and use legal-ball counts.
- Wide/no-ball delivery outcomes are adjudicated before scoring; physics collisions do not directly award runs.
- The current MatchFlowCoordinator remains a one-innings prototype. There is no complete two-innings match orchestration, innings changeover, toss/lineup lifecycle or full tournament fixture engine.
- Delivery adjudication is a foundation, not a complete Laws of Cricket implementation. Calibrated wide/no-ball/foot-fault detection, overthrows, short runs, dead-ball cases, full DRS/reviews, DLS, Super Overs and full replay/third-umpire flow remain incomplete.
- Live fielding is only a chase prototype; pickup, catch, throw, wicketkeeper/stumping and run-out animation/decision loops are not complete.

### Impact Player and awards
- The Impact Player service is rules-driven and has a selection controller, but the scene's live XI/bench owner must subscribe to SubstitutionApplied and update active player, batter, bowler and fielding references.
- Impact Player use is not yet wired into MatchFlowCoordinator or a complete match/innings lifecycle.
- Player of the Match and season awards use transparent game-defined scoring formulas, not official IPL award formulas.
- Player of the Match needs both innings; season awards need the tournament service to feed every completed match into the career season ledger.
- The new snapshot is stored by CareerSave, but automatic orchestration that exports each completed match into the career's season snapshot is still required.

### Players, franchise and tournament
- Player models, ratings and registration validation exist, but there is no verified complete season player database, live auction engine, AI auction bidding, scouting progression or training simulation.
- Franchise and staff finance foundations exist, but full franchise-management screens and season operations remain.
- A full tournament service is still needed for fixture generation, points table, NRR, playoffs, season progression, transfers/replacements and awards across fixtures.

### Presentation and assets
- The procedural ground/stadium and player mannequin are blockouts, not production-quality stadiums, skinned player models or cricket animations.
- Stadium profiles and venue geometry are data-driven, but licensed IPL marks, team logos, player likenesses, sponsor boards, broadcast graphics and official stadium imagery are not included.
- Only original/free assets should be added until licensing is obtained.

### Commentary
- Hindi/English text commentary, match-event milestones and an optional Android on-device TTS bridge are present in the PR chain.
- Voice availability depends on installed offline Android language data; Hindi and English offline playback must be verified on actual devices.
- PR #18 remains separate and must not be dropped. Text commentary remains the fallback.

### Persistence
- Career/profile saves are local JSON with backups; no server or runtime network dependency is required.
- Schema migration and season-ledger snapshots are now present, but crash-recovery behavior, large-season file size, save cadence and Android storage behavior still need device tests.
- The current snapshot is an archive of performance-ledger state; it is not yet a complete career save for fixture progress, full rosters, auction state, injuries, staff contracts, player development and tournament standings.

## Validation status
Not executed in this environment:
- Unity Editor compilation and package resolution.
- EditMode and PlayMode test execution.
- Scene/prefab Inspector wiring and end-to-end manual match.
- Android APK/AAB build, touch input, TTS offline playback, frame-time/memory profiling and save-recovery tests.

The local execution environment did not have Unity, dotnet, mcs or csc available. Therefore all test files in the repository remain authored tests, not passing test results.

## Required next milestones
1. M21: connect the season ledger to completed match results and build two-innings match orchestration.
2. M22: wire Impact Player selection into a real team lineup/bench and MatchFlowCoordinator.
3. M23: implement tournament fixtures, standings, NRR, playoffs and season award aggregation.
4. M24: build full franchise/auction/roster management UI and AI auction logic.
5. M25: complete fielding/wicketkeeping/run/throw/catch mechanics and animation hooks.
6. M26: author production-quality original/free player, stadium, pitch, crowd and broadcast assets.
7. M27: Unity validation, Android device QA, performance optimization, save migrations/recovery and release packaging.

Do not describe the project as a finished or fully playable cricket game until the Unity scene, match lifecycle, Android build and device tests have actually passed.
