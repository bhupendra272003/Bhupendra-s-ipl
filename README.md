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


## M22–M26 — Career and tournament progression
- **M22:** two-innings match-session domain service with target chase, result model and shared career season-performance persistence.
- **M23:** ten-franchise 90-fixture league, points/NRR, playoff progression, champion tracking and tournament snapshot persistence.
- **M24:** Impact Player selection panel with nomination filtering, eligibility preview and substitution event.
- **M25:** preflight validation and match-coordinator bridge for active batter/bowler identities; fielding/animation managers receive a replacement event.
- **M26:** tournament dashboard controller for standings, fixtures, playoffs, champion and result/persistence callbacks.

These are feature-branch code foundations, not yet a complete playable loop. Unity compilation, EditMode/PlayMode test execution, scene/prefab wiring, Android builds and device profiling remain pending. See [M26 tournament dashboard notes](Documentation/M26_TOURNAMENT_DASHBOARD_UI.md) and [updated roadmap](Documentation/ROADMAP.md).


## M27 — Super Over and tie resolution
- Adds one-over/six-legal-ball, two-wicket Super Over innings with wide/no-ball legal-ball handling.
- Repeats tied Super Overs with the batting order reversed, blocks previously dismissed batters and previous-round bowlers, reuses each team's selected ball and reverses the bowling end.
- Connects completed/abandoned Super Over series to match results and tournament fixtures.
- League Super Over winners receive the match win; abandoned series leave a tied result. Playoff ties with an abandoned Super Over can use the higher league-table position fallback.
- See [M27 Super Over rules and integration](Documentation/M27_SUPER_OVER_RESOLUTION.md).

The service is a domain foundation driven by adjudicated deliveries. Time intervals, match-referee cut-offs, ball/end selection UI, mid-Super-Over save/resume, scene wiring, Unity test execution and Android validation remain pending.


M27 also corrects the league table tie-break order (points → wins → NRR → wickets per fair ball), protects tournament state with defensive fixture copies, and adds a fixture selector to the dashboard. The Super Over domain preserves partial figures when a series is abandoned, but does not resume an in-progress Super Over after loading.
