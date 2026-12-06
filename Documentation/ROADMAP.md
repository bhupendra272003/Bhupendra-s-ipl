# Development Roadmap

- [x] **M1 — Offline foundation:** shared types, ruleset data, 1/2/4 bowling quota, player eligibility, local profile save, docs and initial tests.
- [ ] **M2 — Franchise and career:** career slots, team identity, budget validation, staff roles/contracts, stadium and kit metadata. Code foundation and EditMode tests added on feature branch; Unity validation pending.
- [ ] **M3 — Player ecosystem:** player schema, attributes, roles, nationality, associate players, contracts, fitness/form/fatigue.
- [ ] **M4 — Auction:** auction flow, lot order, purse validation, AI bidding and squad construction.
- [ ] **M5 — Direct tournament:** season rosters, exchange/replacement eligibility, fixtures, standings, NRR, playoffs and awards.
- [ ] **M6 — 3D cricket foundation:** URP scene, stadium blockout, player rigs, cameras, animation state machines and input.
- [ ] **M7 — Match engine:** batting, bowling, fielding, wicketkeeping, running, physics, score resolution and AI.
- [ ] **M8 — Presentation:** home/away kits, grounds, pitch/weather/day-night, crowd, commentary, sound and UI.
- [ ] **M14 — Live commentary:** original Hindi + English broadcast-style text calls, language selection, score-aware situations and optional future offline voice output. Text engine and match-flow hook are prototyped; Unity validation and HUD wiring pending.
- [ ] **M15 — Broadcast intelligence:** batter/team milestones, partnership milestones and breakups, over summaries, and late-chase pressure calls derived from authoritative score changes. Code and EditMode tests are prototyped; Unity validation pending.

## M3 presentation foundation (prototype)
- [x] Add read-only match HUD state and score/overs/target/RRR presenter.
- [x] Add touch-input router between UI panels and gameplay subscribers.
- [x] Add safe-area fitter for mobile display cutouts.
- [x] Add lightweight follow-camera fallback for early scene blockout.
- [x] Add EditMode tests for legal-ball overs and required run rate.
- [ ] Build the actual Unity scene, assign Inspector references and run Unity tests on device.
- [ ] **M9 — Career depth:** player growth, scouting, injuries, fatigue, staff impact, contracts and season progression.
- [ ] **M10 — Android optimization and release:** device profiling, quality tiers, memory/thermal tuning, offline integrity, QA and APK/AAB.

## Match UI and controls prototype
- [x] Add touch command contracts for batting shots, running intent and bowling delivery.
- [x] Add swipe-based eight-direction batting pad and shot selection/timing controls.
- [x] Add drag-to-target bowling pad, delivery selection, power slider and release control.
- [ ] Create and wire actual Unity Match scene and responsive HUD.
- [ ] Connect UI commands to the shared match engine and add tutorial/accessibility options.
- [ ] Import and validate original/free 3D assets, cricket animations and audio.
- [ ] Profile graphics and controls on real Android devices.

Milestones are gated by tests and playable acceptance criteria. No complete-game claim until match, tournament and career loops are implemented and tested on Android hardware.


## M16 — Offline Hindi/English Voice Commentary
- [x] Android on-device TTS bridge with network-required and not-installed voice rejection.
- [x] Prioritized speech events for wickets, boundaries and match milestones; routine deliveries remain text-only.
- [x] Voice enable/rate controls and text-only fallback.
- [x] EditMode speech-policy tests and Android manifest service query.
- [ ] Unity compilation and EditMode execution.
- [ ] Android APK build, airplane-mode Hindi/English voice checks and device profiling.


## M17 — Player Ecosystem Foundation
- [x] Player profile schema, role/hand/bowling style, attributes, condition, injury and contract data.
- [x] Role-weighted overall rating helper.
- [x] Configurable squad/overseas registration validation with associate-country and custom blocked-country policy.
- [x] Seven EditMode tests authored.
- [ ] Unity compile and Test Runner validation.
- [ ] Verified player database, career-save integration, progression, scouting and auction transactions.

## M18 — Player Performance and Leaderboards
- [x] Event-driven batting, bowling and named wicket-fielder records.
- [x] Orange/Purple Cap, boundaries, batting/bowling efficiency, bowling figures and fielding rankings.
- [x] Tournament aggregate and team-filtered ranking queries, with sample-size thresholds.
- [x] Match-history rows and a uGUI leaderboard presenter controller.
- [ ] Unity compilation, EditMode tests, scene wiring, season-save persistence and Android validation.


## M19 — IPL awards, Impact Player and stadiums
- [x] Match-level Player of the Match scoring suggestion and manager override.
- [x] Season-level Player of the Tournament and MVP scoring suggestions.
- [x] Emerging Player award hook with season-provided eligibility predicate.
- [x] Versioned IPL 2026 rules profile (20-over match, squad/overseas limits, salary-cap/match-fee data, Powerplay, DRS, DLS, Super Over and Impact Player flags).
- [x] Impact Player substitution validator with one-use, nominated list, overseas and batter-count restrictions.
- [x] Ten primary home grounds plus three additional 2026 home venues and split home fixtures.
- [x] Original stadium seat palettes, roof/pavilion/floodlight silhouettes and HPCA mountain backdrop.
- [ ] Integrate Impact Player into match flow and UI; support both innings and season ledger persistence.
- [ ] Build realistic venue-specific 3D geometry, roof/pavilion/camera/crowd systems and Android profiling.
- [ ] Unity compilation, EditMode/PlayMode execution and Android device validation.


## M20–M26 — Career, tournament and match integration foundations
- [x] **M22 — Two-innings match session:** first innings, innings break, target chase, result model and shared career season-performance ledger bridge. Domain tests authored; Unity validation pending.
- [x] **M23 — Tournament engine:** ten-team, 90-fixture double round-robin, points/NRR, top-four playoffs, champion and career snapshot persistence. Added safe fixture lookup after review found a test compile issue; Unity validation pending.
- [x] **M24 — Impact Player selection UI:** nominated substitute/current XI picker, eligibility preview, apply action and event contract. UI scene wiring pending.
- [x] **M25 — Impact Player match bridge:** preflight gate, active batter/bowler identity updates, bowler over-boundary guard, fielding identity event and replaced-batter statistics correction. Fielding rig subscribers still pending.
- [x] **M26 — Tournament dashboard:** points table, fixture list, playoff bracket, champion display, result callbacks and snapshot-change event for career persistence. Scene/prefab wiring pending.
- [ ] **M27 — Super Over and tie resolution:** add official-style Super Over innings, team/batter/bowler eligibility, repeated Super Overs until a winner, and connect resolved results to league/playoff points.
- [ ] **M28 — Tournament calendar and venue allocation:** season fixture dates, venue splits, home/away schedule, rest/travel constraints and calendar UI.
- [ ] **M29 — Awards season-end integration:** combine both innings and career season ledger, award nomination/override screens, Orange/Purple Cap and emerging-player rules.
- [ ] **M30 — Match scene integration and acceptance:** connect two-innings MatchSessionCoordinator to the 3D match scene, scorecard, Impact Player, commentary, lineup and persistence; create actual prefabs/scenes and validate on Android.

All items marked complete above mean the code foundation and documentation/tests were added to feature branches. They do not mean Unity compilation, test execution, scene wiring or Android device validation has happened. Merge dependencies in order; do not merge stacked feature branches out of sequence.


## M27 — Super Over and tie resolution
- [x] One-over innings, six legal balls, two-wicket cap and target chase.
- [x] Regulation second-innings team bats first; repeated Super Overs alternate batting order.
- [x] Enforce nominated-player participation, dismissed-batter exclusion, previous-bowler exclusion, ball reuse and opposite bowling end.
- [x] Super Over result/abandonment bridge into MatchSessionCoordinator and MatchResult.
- [x] Tournament league points, playoff higher-table fallback, NRR exclusion for unresolved ties.
- [x] Correct equal-points table order to wins → NRR → wickets per fair balls.
- [ ] Unity compilation, EditMode/PlayMode execution, match-scene UI wiring, Android build and device validation.
