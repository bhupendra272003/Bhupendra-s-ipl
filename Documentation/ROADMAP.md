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


## M32 — Super Over and career result integration
- [x] MatchSessionCoordinator attaches a completed/abandoned Super Over snapshot to the regulation match result.
- [x] League Super Over winner/tie scoring is validated by TournamentService.
- [x] Abandoned playoff Super Over uses the higher league-table position through the active match-bound coordinator.
- [x] Fixture result event continues through the offline tournament + season-ledger autosave chain.
- [x] One unsuccessful review per Super Over innings; review counts persist in round snapshots.
- [ ] Per-delivery Super Over checkpoint/resume, nomination/review UI, scene wiring and Android validation.


## M33 — Fielding, running and crease adjudication
- [x] Define deterministic domain boundaries for running, crease evidence, fielding evidence and catch/run-out adjudication.
- [x] Define EditMode acceptance tests and Unity/Android validation gates.
- [x] Inspect existing M32 delivery adjudication, innings scoring and match-flow services; keep the existing scoring pipeline authoritative.
- [x] Add two-batter running state, completed-run accounting, end-specific crease evidence and timestamped run-out resolution.
- [x] Add clean-catch evidence adjudication and a delivery-scoped terminal-result guard as domain foundations.
- [x] Author EditMode tests for completed/cancelled runs, crease safety, stale/duplicate run-out evidence, catches and terminal-result idempotency.
- [x] Connect catch/run-out evidence to the existing DeliveryAdjudicator and InningsScoringEngine through a delivery-scoped commit guard; add pipeline tests for catch/run-out scoring and duplicate delivery rejection.
- [x] Connect the fielding pipeline to MatchSessionCoordinator and MatchFlowStateMachine; commit each delivery once through the match lifecycle and existing player-performance ledger.
- [x] Add `MatchFlowCoordinator.SubmitFieldingAdjudication` so catch/run-out evidence reaches the existing live HUD, commentary, player ledger, batter-change and bowler-change flow.
- [x] Publish a canonical MatchDeliveryEvent with innings, teams, accepted outcome, score snapshot and phase for scorecard/commentary/statistics subscribers.
- [x] Derive striker, non-striker and completed runs from BatterRunningState; rotate strike after completed runs and at over end, including replacement handling for a wicket on the final ball.
- [x] Add a scene-facing `FieldingEvidenceSceneAdapter` API for delivery-scoped running, catch control, boundary, confirmed wicket-break and crease-grounding evidence; publish timestamped ball-ground contact from `BallGroundContactTracker`.
- [x] Add Unity scene-facing batter ground-contact, batter identity and crease-approach/safe-zone sensor components with transition-only timestamped evidence.
- [x] Add Unity Animation Event relay and physical bail/stump displacement sensor components for fielding evidence.
- [ ] Wire Inspector references and physical fielder-hand, stump/bail-break and batter-crease trigger/animation relays to the adapter; connect the adapter in the Match scene and exercise it in PlayMode.
- [x] Publish match-completion and post-Super-Over result-update events from `MatchSessionCoordinator` with observer-failure isolation.
- [x] Add `MatchDeliveryCareerAutosaveBridge` to persist each canonical accepted delivery, the season performance snapshot and the completed/updated match result through `CareerSaveService`.
- [ ] Add a complete, validated resumable innings checkpoint (current metadata and season ledger are persisted, but active innings reconstruction is not implemented).
- [ ] Execute all authored EditMode and PlayMode tests; wire the Unity match scene and validate on Android ARM64 offline.

See [M33 implementation scope](M33_FIELDING_AND_CREASE_ADJUDICATION.md).


## M33 — Fielding and crease adjudication (feature branch prototype)
- [x] Deterministic running, catch and run-out evidence services connected to the existing delivery scoring path.
- [x] Unity fielding evidence adapter, animation relay, ball-ground, crease-grounding and wicket-break sensor components.
- [x] Unified Match Scene Evidence Controller validates shared adapter wiring, both batting ends, duplicate/missing sensors and animation relay references; signals when a settled delivery is ready for umpire/AI input.
- [x] Authored targeted EditMode and PlayMode coverage for domain, scene evidence and configuration validation.
- [x] Add an Editor-only graybox builder that generates a Match scene with ball/launcher, batter grounding proxies, both crease and wicket sensor ends, four boundary trigger segments and the shared evidence controller.
- [x] Add generated batting/bowling touch HUD and connect its command path to the existing match flow.
- [x] Add a scorekeeper/umpire decision builder and touch controls for dot, 1–6, wide, no-ball, bye and leg-bye results.
- [x] Route settled-delivery decisions through the existing FieldingEvidenceSceneAdapter and FieldingDeliveryPipeline; physical boundary, clean-catch and run-out evidence retains precedence and is not bypassed by the score buttons.
- [x] Add a deterministic delivery-legality evidence resolver with no-ball-over-wide precedence, incomplete-evidence rejection, and active-delivery identity checks when routing wide/no-ball calls into the umpire controller.
- [x] Add a delivery-scoped Unity ball-plane sensor for interpolated batter-plane crossing, no-bounce full-toss height references, independent wide-guideline/reach thresholds, configured bat/batter collision contact and grounded front-foot line trigger; wire it into the fielding adapter, umpire controller and graybox builder.
- [ ] Calibrate batter stance/handedness, waist/head references, front-foot line direction and sole-ground probe; connect authoritative bouncer-count, fielding-restriction and other enabled no-ball rule state to the per-delivery evidence-completion API. Richer ball-flight inference remains pending; non-fielding dismissal methods and gated graybox HUD controls are implemented.
- [ ] Run the builder in Unity, inspect and commit the generated scene/prefabs; wire animation events and physical fielding interactions; calibrate crease geometry, ground layers and wicket thresholds.
- [ ] Execute Unity EditMode/PlayMode tests and Android ARM64 airplane-mode validation.
- [ ] Complete a resumable live-innings checkpoint only after full scoring/session state export and restore is implemented.

- [ ] Verify generated scene hierarchy, trigger routing and physics in Unity Editor; no scene-generation or Unity test run has been performed in the current environment.


### M33 competition-rule evidence follow-up
- [x] Add a configurable per-over short-pitched-delivery counter with explicit over/delivery identity, duplicate/stale rejection and deterministic limit-breach evidence.
- [x] Add authoritative per-delivery inputs for illegal bowling action and fielding-restriction breach; missing enabled checks remain incomplete rather than defaulting to fair.
- [x] Add a scene bridge that forwards completed rule evidence to the ball legality sensor only for the matching active delivery.
- [ ] Connect the bridge to the live match/over lifecycle and the real bowler-action/fielding-position systems; choose the bouncer limit from the active competition/season ruleset.
- [ ] Execute the new EditMode tests and validate the bridge in the generated Unity scene.



### M33 lifecycle and dismissal integration
- [x] Give each launched delivery a stable match-flow ID and expose a legal-ball-derived over ID.
- [x] Reuse the ID across fielding, legality and competition-rule evidence; explicitly close an old tracker over before opening the next.
- [x] Cancel unresolved additional-rule observations without incrementing the bouncer count.
- [x] Expose authoritative external rule-fact reporting and completion through the adapter; wire the rule bridge in the graybox scene builder.
- [x] Add validated Bowled, LBW, Stumped and Hit Wicket submission methods while keeping caught/run-out evidence-only.
- [ ] Connect real bowling-action and fielder-position sensors.
- [x] Add gated Bowled, LBW, Stumped and Hit Wicket controls to the generated touch HUD; keep caught/run-out evidence-only.
- [ ] Run Unity compilation, EditMode/PlayMode tests and generated-scene validation.


### M33 umpire dismissal HUD follow-up
- Render dedicated Bowled, LBW, Stumped and Hit Wicket buttons in the generated umpire panel.
- Gate button interactability on a settled active delivery with no unresolved running attempt, completed runs or boundary evidence.
- Keep caught and run-out decisions exclusively on the physical fielding-evidence path; DeliveryAdjudicator remains authoritative for dismissal legality.
- Add EditMode coverage for dismissal-control eligibility.
- Unity compilation and test execution remain pending.

- [x] Prevent non-fielding dismissal controls from overriding a delivery that already has physical catch/run-out evidence; add regression coverage.


### M33 independent competition-rule provider integration
- [x] Split illegal-action, short-pitched-delivery and fielding-restriction observations into independent delivery-scoped reports.
- [x] Require every enabled provider to report before rule completion; stale and duplicate provider reports are rejected.
- [x] Add a scene observation relay and wire it into the generated graybox MatchSystems root.
- [x] Keep disabled rule checks from accumulating hidden bouncer counts.
- [ ] Connect calibrated bowling-action, bouncer classification and fielding-position sensors to the relay.
- [ ] Execute EditMode/PlayMode tests and validate provider callbacks in Unity.


### M33 fielding restriction scene measurement
- [x] Add a calibrated fielding-circle sensor that counts a complete set of unique fielder transforms at the delivery-release instant.
- [x] Keep phase-specific outside-circle allowances supplied by the active competition rules controller; do not hardcode powerplay limits in the sensor.
- [x] Reject incomplete layouts, duplicate transforms, duplicate delivery evaluations and stale delivery IDs.
- [ ] Populate and calibrate all 11 fielder root transforms in the real match scene; connect the match phase/rules controller to the release callback.
- [ ] Run the authored PlayMode tests and validate the release-time capture in Unity.


### M33 fielding release integration
- [x] Expand the generated match graybox to 11 distinct fielder roots, each with a chase controller and animation evidence relay.
- [x] Register all 11 fielder controllers with MatchFlowCoordinator and all 11 transforms with the fielding-circle sensor.
- [x] Publish a delivery-release event after the BallInFlight state notification so the adapter opens the delivery evidence session before fielding positions are sampled.
- [x] Add an explicit phase-rule provider; no fielding allowance is assumed until the competition/innings controller supplies one.
- [x] Capture the fielding-circle count synchronously at delivery release and reject missing phase configuration.
- [ ] Connect the actual IPL/competition phase schedule to SetActivePhase and validate phase transitions in a live innings.
- [ ] Calibrate tactical fielder positions and circle geometry in Unity; run scene, EditMode and PlayMode tests.


### M33 season-driven fielding phase schedule
- [x] Resolve powerplay/post-powerplay fielding allowances from the validated IPL season profile and legal-ball progress.
- [x] Switch phase at the exact configured powerplay boundary and keep custom-format/profile mismatches unconfigured.
- [x] Add a scene controller that refreshes the phase provider from authoritative match score updates.
- [x] Author six EditMode tests for phase transition, profile values and invalid inputs.
- [ ] Configure the generated Match scene with the selected season profile; integrate second-innings lifecycle and explicit custom 5/10-over fielding profiles.
- [ ] Execute Unity compilation/EditMode/PlayMode tests and validate release-time sampling in the generated scene.


## M114 — Impact Player batting eligibility
- [x] Record opening and incoming batters in the managed team state used by substitution eligibility.
- [x] Reset only the chase team's per-innings batting history at the second-innings boundary while retaining match-level Impact Player usage.
- [x] Add required Unity EditMode CI gates for batter tracking and innings reset.
- [ ] Run Unity CI and verify the generated Match scene on Android ARM64.
