# IPL LEGENDS

Offline-first 3D cricket franchise simulator for Android, built with Unity 6 LTS and C#.

> M1 foundation is committed on `main`. M2 franchise/career foundations and the mobile match-control prototype are developed on separate feature branches. This is not yet a playable cricket game.

## Locked product requirements
- Android only; Unity 6 LTS, C#, URP, realistic 3D target.
- Fully offline at runtime: no login, server, cloud database, remote API or online multiplayer.
- Two modes: Franchise Owner / Auction and Direct Tournament.
- Ten IPL franchises; squad size and season rules are data-driven.
- Associate-country players are supported. Pakistan (PAK) and Bangladesh (BAN) are blocked by this game's custom eligibility policy in both modes.
- Bowling caps are centrally enforced: 5 overs = 1 per bowler; 10 overs = 2; 20 overs = 4.
- Manual and AI matches must share the same rules/match engine.
- Free and original assets initially; real-world marks, likenesses and broadcast assets require appropriate licensing.

## Repository layout
- `Assets/Game/Scripts/` runtime C# systems
- `Assets/Game/Data/Rulesets/` versioned JSON rulesets
- `Tests/EditMode/` rule, policy and management-system tests
- `Documentation/` architecture, rules, licensing, milestones and roadmap

## Mobile match controls
- Batting: choose Defensive/Ground/Loft, swipe to aim across eight directions, tap TIMING, and use RUN/CANCEL RUN.
- Bowling: choose Fast/Swing/Seam/Off-spin/Leg-spin, drag a pitch target for line and length, set power and tap RELEASE.
- The UI sends timestamped input commands through the match input router. M12 connects the bowling launch, batting contact, fielder chase prototype, umpire evidence submission and authoritative innings scoring; scene wiring and validation are still required.
- See [match UI and touch controls](Documentation/MATCH_UI_AND_TOUCH_CONTROLS.md).

## Free toolchain
The repository already includes URP, Input System, uGUI, Cinemachine and Unity Test Framework packages. No paid plugin is required for the current prototype. Blender can be used for original 3D models and animation authoring.

## Open in Unity
1. Install Unity Hub and a supported Unity 6 LTS Editor with Android Build Support (SDK, NDK and OpenJDK modules).
2. Clone this repository and open the repository root in Unity Hub.
3. Let Unity import packages, then run EditMode tests from Window > General > Test Runner.
4. Create and wire scenes following the documentation.
5. Set Android as the active build platform after installing Android modules.

## Milestone status
- **M1:** offline core, shared rules, eligibility and local profile foundation committed to `main`.
- **M2:** franchise identity, budget/staff contracts and local career slots on `feature/m2-franchise-career`.
- **Touch-control prototype:** batting/bowling command models and uGUI controls on `feature/match-ui-touch-controls`.
- **M10:** deterministic innings scoring foundation for batter runs, extras, legal balls, bowler quotas, wickets and innings completion on `feature/m10-innings-scoring-engine`.
- **M11:** delivery adjudication foundation for fair/wide/no-ball calls, four/six classification, catch/run-out decision helpers, boundary and wicket event detectors on `feature/m11-umpire-adjudication`.
- **M12:** match-flow coordinator and deterministic delivery state machine connect launch, ball settlement, adjudication, scoring, basic strike rotation, batter/bowler change gates and HUD refresh on `feature/m12-match-flow-integration`.
- **M13:** PlayMode test assembly covers the adjudication → scoring → flow pipeline, over/bowler gating, target completion and prototype ball settlement on `feature/m13-playmode-validation`.
- **M14:** original Hindi + English / Hindi / English situation-aware text commentary is connected to accepted match deliveries on `feature/m14-bilingual-commentary`; Unity validation and HUD scene wiring remain pending.
- **M15:** commentary intelligence adds batter/team milestones, partnership calls, over summaries and close-chase pressure based on accepted match outcomes on `feature/m15-broadcast-commentary-intelligence`; Unity tests and Android font verification remain pending.
- **Still not implemented:** calibrated automatic wide/no-ball and boundary decisions, complete catch/run-out/fielding play, running and crease tracking, full scorecard, auction, tournament simulation, wired/validated Unity match scenes, production 3D assets/animations or installable APK.

See [development roadmap](Documentation/ROADMAP.md).

## Safety and project boundaries
This repository is independent. Do not modify the user's VyronOS or VYRON AI repositories.

## License
Source licensing and asset licensing are tracked separately. Until a license is explicitly added, do not assume third-party IPL branding or player likeness rights are granted.


### M16: Offline voice commentary
Optional Android on-device Hindi/English text-to-speech is now prototyped on the M16 branch. It only selects installed voices that do not require a network connection; if a suitable voice is missing, the existing on-screen commentary remains available. See [M16 implementation notes](Documentation/M16_OFFLINE_VOICE_COMMENTARY.md). Unity and Android device validation are still pending.


### M17: Player ecosystem
The M17 branch adds reusable player profiles, attributes, fitness/form/fatigue/injury condition, contracts, role-weighted ratings and configurable squad registration validation. It is a data foundation, not a populated real-player database or auction system. See [M17 player ecosystem notes](Documentation/M17_PLAYER_ECOSYSTEM.md). Unity tests remain pending.

## M18 — Player Performance and Leaderboards
Adjudicated match outcomes now feed player batting, bowling and fielding records, tournament-wide and franchise-filtered leaderboards, and match history. See Documentation/M18_PLAYER_PERFORMANCE_AND_LEADERBOARDS.md. Unity validation and Android scene wiring remain pending.


## M19 — IPL awards, Impact Player and stadium research
- Added match Player of the Match, season Player of the Tournament and MVP scoring suggestions with manual override.
- Added a uGUI awards presenter for match and season ledgers.
- Added a season-configurable Impact Player validation service, including nominated substitutes, one-use lockout, entry windows, overseas rules and the 11-batter limit.
- Added an IPL 2026 season profile using published 2026 playing conditions and 2025–27 player regulations.
- Added ten primary home stadiums and three additional 2026 home venues, with split home-match assignments and original visual design notes.
- Added venue-specific seating palettes, roof-canopy profiles, pavilion blocks, floodlight towers and an HPCA mountain backdrop to the procedural blockout.
- Research and image reference notes: [IPL Rules and Stadium Research](Documentation/IPL_RULES_AND_STADIUM_RESEARCH.md).
- Implementation notes: [M19 Awards, Impact Player and Stadiums](Documentation/M19_AWARDS_IMPACT_AND_STADIUMS.md).
- Unity compilation, tests, actual scene wiring and Android validation remain pending.


## M32 — Super Over and career result integration
- [x] MatchSessionCoordinator attaches a completed/abandoned Super Over snapshot to the regulation match result.
- [x] League Super Over winner/tie scoring is validated by TournamentService.
- [x] Abandoned playoff Super Over uses the higher league-table position through the active match-bound coordinator.
- [x] Fixture result event continues through the offline tournament + season-ledger autosave chain.
- [x] One unsuccessful review per Super Over innings; review counts persist in round snapshots.
- [ ] Per-delivery Super Over checkpoint/resume, nomination/review UI, scene wiring and Android validation.


## M33 — Fielding, running and crease adjudication
- Added deterministic two-batter running, timestamped crease/run-out evidence, clean-catch validation and boundary precedence.
- Added `FieldingDeliveryPipeline` and `MatchFlowSessionBridge` to route one adjudicated outcome through the existing `DeliveryAdjudicator`, `MatchFlowStateMachine` and `MatchSessionCoordinator`.
- Added `MatchFlowCoordinator.SubmitFieldingAdjudication` to feed fielding evidence into the live Unity HUD, commentary, player-ledger and batter/bowler-change flow.
- Match deliveries now publish a canonical `MatchDeliveryEvent` after authoritative innings scoring and `PlayerPerformanceLedger` updates.
- Added completed-run strike rotation, over-end strike rotation and dismissed-batter replacement at the batter-change gate.
- Authored 28 EditMode tests covering domain decisions, scoring, ledger events, flow transitions, duplicate delivery rejection and end-of-over wicket handling.
- Added `FieldingEvidenceSceneAdapter` as a scene-facing evidence collector, timestamped ball-ground-contact publication, and six adapter, two animation-relay, two wicket-break sensor and three batter crease-grounding PlayMode tests (authored, not executed).
- Added canonical `MatchCompleted` / `MatchResultUpdated` notifications and `MatchDeliveryCareerAutosaveBridge` to save accepted delivery metadata, season performance and final match results to the local career JSON slot.
- Added two EditMode autosave tests (authored, not executed). These delivery snapshots are audit/checkpoint metadata, not a complete resumable innings save.
- Added `FieldingEvidenceAnimationRelay` for run, fielder collection/throw, catch, wicket-break and crease-grounding Animation Events, plus `WicketBreakStateSensor` for bail/stump displacement evidence.
- Added `BatterGroundContactSensor`, `BatterGroundingIdentity` and `BatterCreaseGroundingSensor` for physical bat/foot ground contact and safe/unsafe crease-state transitions.
- Actual Match scene Inspector wiring, ground-layer and crease-geometry calibration, Unity test execution and Android device validation remain pending.
- See [M33 Fielding and Crease Adjudication](Documentation/M33_FIELDING_AND_CREASE_ADJUDICATION.md).


## M33 fielding and crease evidence (feature branch)
The M33 prototype includes delivery-scoped fielding evidence and a `UnifiedMatchSceneEvidenceController` composition layer. The controller validates that the same adapter is used by both crease sensors, both wicket-break sensors and the configured animation relays. It signals when the ball has settled but deliberately requires umpire/AI input before scoring. See [M33 fielding and crease adjudication](Documentation/M33_FIELDING_AND_CREASE_ADJUDICATION.md). The code and tests are on the open draft PR; actual Match scene wiring and Unity/device validation remain pending.


## Generate the M33 Match scene graybox
An Editor-only scene builder is available at `Assets/Editor/M33MatchSceneBuilder.cs`. Open the project in Unity 6 LTS, wait for script compilation, then run **IPLLegends → M33 → Build Match Scene Graybox**. It creates `Assets/Scenes/M33_MatchScene.unity` with a pitch/ground blockout, ball physics, bowling launch markers, placeholder batter/fielders, both wicket and crease evidence rigs, four boundary trigger segments, the fielding evidence adapter and the unified scene controller. The generated scene is a wiring scaffold, not final art or a fully playable scored match. It now includes a runtime touch HUD for bowling, batting, running, placeholder batter/bowler changes and a post-delivery umpire/scorekeeper panel. Physical boundary classification and catch/run-out evidence are resolved through the existing fielding pipeline; the scorekeeper records batter runs and calls that are not yet inferred from physical sensors. See [M33 Touch HUD](Documentation/M33_TOUCH_HUD.md). Player rigs/animations, fielder hand/throw triggers, camera polish, physical tuning and Unity validation remain required. Commit the generated scene and its Unity-created `.meta` files after inspecting them in the Editor.


## M33 delivery legality resolver
The M33 branch now includes an evidence-based legality resolver for front-foot faults, configured illegal-delivery conditions, bouncer/fielding-restriction breaches and wide calls. No-ball takes precedence over wide; incomplete or unidentified evidence does not silently become a fair ball. Resolved wide/no-ball calls can be submitted through the existing umpire controller, which rejects stale delivery IDs. The resolver does not infer these facts from raw coordinates: calibrated sensors and current competition rules must supply the observations. See [M33 Delivery Legality](Documentation/M33_DELIVERY_LEGALITY.md). Unity compilation, sensor calibration and test execution remain pending.


### M33 calibrated delivery-legality scene sensors
The match graybox now wires a delivery-scoped ball-plane sensor, batter waist/head reference markers, configured bat/batter collision targets, and a grounded bowler-front-foot landing trigger. The sensor interpolates the ball's batter-plane crossing, measures full-toss height against the configured batter references, and evaluates lateral wide-guideline position separately from calibrated normal-stroke reach. It feeds the active delivery ID into the existing legality resolver and umpire controller. The scene builder also adds a movable bowler-foot proxy for calibration. The sensor accepts a per-delivery completion signal plus illegal-action, bouncer-limit and fielding-restriction evidence from the authoritative rules subsystem; it refuses to call a delivery complete until that subsystem confirms every enabled rule check. See [M33 Delivery Legality](Documentation/M33_DELIVERY_LEGALITY.md). Unity compilation, trigger/physics calibration and test execution remain pending.


### M33 competition legality
M33 includes a configurable per-over competition-rule evidence tracker and a delivery-identity-checked scene bridge for bouncer limits, illegal bowling actions and fielding restrictions. The active match/over controller supplies delivery/over identity, while independent bowling-action, bouncer-classification and fielding-position providers report through M33CompetitionRuleObservationRelay. Each enabled provider must report for the active delivery; these checks are not inferred from ball coordinates. See Documentation/M33_DELIVERY_LEGALITY.md.



### M33 lifecycle and dismissal follow-up
The match-flow coordinator now creates a stable delivery ID and derives over identity from legal-ball progress. Fielding, legality and competition-rule systems share that ID; unresolved rule observations are cancelled without incrementing the bouncer counter. The graybox builder wires the competition-rule bridge to the ball legality sensor. The umpire controller exposes validated Bowled/LBW/Stumped/Hit Wicket methods, now wired to gated generated HUD buttons; the relay is wired, while calibrated physical bowling-action and fielder-position observation sources remain pending.


### M33 umpire dismissal controls
The generated scorekeeper panel includes Bowled, LBW, Stumped and Hit Wicket controls. They are enabled only for an eligible settled delivery with no unresolved running attempt, completed runs, boundary evidence or a physical catch/run-out decision is present. Caught and run-out remain evidence-only dismissals. The authoritative delivery adjudicator validates dismissal legality.


### M33 fielding-restriction scene sensor
A calibrated `M33FieldingRestrictionSceneSensor` now counts the unique fielder transforms outside the inner circle at delivery release. The active competition/phase controller supplies the permitted outside-circle count; the sensor does not hardcode a powerplay rule. Missing or duplicate player transforms and stale/duplicate delivery reports remain unresolved. The current graybox has only one placeholder fielder, so the sensor is not wired there yet. See [M33 Delivery Legality](Documentation/M33_DELIVERY_LEGALITY.md). Unity compilation and test execution remain pending.


### M33 11-player fielding restriction integration
The M33 graybox now creates 11 individual fielder roots and samples their positions at the delivery-release event. A new explicit phase-rule provider supplies the maximum permitted outside-circle count; it starts unconfigured, so no competition-specific allowance is guessed. The fielding sensor remains incomplete until the actual match/competition controller supplies its phase schedule. The generated positions are graybox placeholders, not final tactics. See [M33 Delivery Legality](Documentation/M33_DELIVERY_LEGALITY.md).
