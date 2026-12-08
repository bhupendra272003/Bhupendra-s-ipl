# IPL LEGENDS — Complete Project Recheck (2026-12-07)

## Audit scope and confidence
This is a fresh GitHub static audit of source, branch history, pull requests, scenes, build settings, assets and tests. It is not a Unity Editor compile, Unity Test Runner result, Play Mode session, Android build or physical-device test. Those require the Unity project/editor environment.

## Current repository state
- Repository: `bhupendra272003/bcr-vyron-ipl`
- Default branch: `main`
- Working branch: `feature/m66-combined-gameplay-ai`
- Latest audited commit before this report: M68 scene validator commit.
- The latest GitHub compare check during this recheck reported the working branch as **835 commits ahead and 7 behind main** (the count increases with each feature-branch commit). This is a large divergent history, not a simple seven-commit feature branch. Do not merge this branch directly to main or rebase/force-push without inspecting the full commit graph and preserving all feature work.
- PR #56 (M65) and PR #57 (M66) remain draft PRs in a stacked feature-branch chain. PR #57 targets the M65 feature branch, not main.
- Feature branch tree: 353 entries, 186 C# source files, 5 Unity scenes, 73 authored test source files.
- Asset inventory currently has 0 FBX/OBJ/Blend models, 0 animation clips/controllers, 0 audio files, 0 prefabs and 0 material assets.
- No GitHub Actions workflow files were found. There are no automated CI results proving compilation or tests.

## Work completed in the audit/development batch
1. Fixed missing `BowlingLinePlan.Body` enum member used by the M66 short-ball branch.
2. Configured the EditMode assembly definition with `optionalUnityReferences: ["TestAssemblies"]`.
3. Copied the exact approved root `bcr logo.png` to `Assets/Resources/BCRGroupLogo.png` with Unity texture metadata. This matches the BCR branding overlay's Resources.Load path.
4. M67: added `OfflineOpponentDecisionService`, a deterministic adapter that converts existing M65 batting and M66 bowling recommendations into the existing `BattingShotCommand` and `BowlingDeliveryCommand` types. It maps delivery, line and length and rejects invalid input/exhausted bowler quota.
5. M67: added four EditMode test cases for batting command creation, bowling mapping, quota rejection and invalid input.
6. M68: added an Editor menu workflow to build and statically validate the registered match scene, plus a separate additive validation command. It checks required components, fielder/wicket counts, critical serialized references and Build Settings. It reports errors without inventing missing references.
7. Updated the M66 PR description and audit documentation to record these changes and outstanding gates.

## Implemented foundations (not proof of complete playable game)
- 5/10/20-over ruleset support and bowler quotas: 1/2/4 overs per bowler respectively.
- Delivery adjudication, innings scoring, two-innings session lifecycle, match result and performance ledger.
- Career/franchise persistence, squad registration, Playing XI selection and offline match-bootstrap data services.
- Tournament, standings, playoff and Super Over domain services.
- Batting contact, bowling launch/physics and fielding chase/collection/throw/relay/run-out/keeper evidence code.
- Commentary text and optional Android TTS bridge.
- Front-end navigation, touch HUD components and BCR branding overlay.
- M65 batting recommendation and M66 bowling recommendation policies.
- M67 policy-to-command adapter and M68 static match-scene validator.

## Confirmed remaining blockers

### P0 — Branch integration and release history
- The complete feature stack is not in main. PR #56/#57 are stacked draft PRs.
- The working branch is 834 commits ahead and 7 behind main. First map the commit graph and identify the intended release base. Build a dedicated integration branch, preserve main, and reconcile history in dependency order. Do not merge the 834-commit feature history into main blindly.

### P0 — Generated match scene is not committed
- The committed `Assets/Scenes/IPLLegends_Match_Blockout.unity` is still the small graybox scene. Its current YAML does not contain the expected `MatchFlowCoordinator`, bootstrap bridge, lifecycle presenter, touch HUD or batting/bowling controllers.
- `Assets/Editor/M33MatchSceneBuilder.cs` contains the scene builder that creates and wires these components.
- Run Unity Editor menu **IPLLegends → M67 → Build And Validate Match Scene**. Inspect the Console output and hierarchy. Fix every validation error, run Play Mode, then commit the generated scene and its metadata.
- The new M68 validator is authored but has not been executed in Unity here.

### P0 — CPU opponent is not yet live gameplay
- M65/M66 policies previously were not called by the live controllers. M67 now converts recommendations into existing command types, but it deliberately does not decide when to issue them.
- Still required: a scene-level CPU opponent director, human/CPU side selection, CPU bowling on bowling turns, CPU batting timing during ball flight, batter/bowler attribute inputs, run intent/runner AI, over/batter change handling and robust state-machine scheduling.
- CPU actions must use the same command pipeline as human input and must never bypass delivery legality, ball physics, evidence capture or authoritative scoring.

### P0 — Runtime rules and fielding integration
- Generated match scene must be verified for 11-player identities, selected keeper, fielding controller wiring, possession, catches, throws, relay, run-out/stumping evidence and adjudication.
- Run complete 5/10/20-over matches and verify extras, no-balls, wides, byes/leg-byes, boundaries, strike rotation, wickets, all-out, chase completion, innings break, tie/Super Over and bowler quotas.
- Verify every dismissal and run is adjudicated once only; check duplicate collision/evidence events and missing-reference fallbacks.

### P1 — Franchise and tournament completeness
- Add a bundled, verified and appropriately licensed player catalogue; current career/player registration foundations do not equal a complete shipped IPL database.
- Complete auction player pool/lots, AI bidding, purse deduction, squad limits, retention, releases, replacement and transaction history.
- Prove fixture generation, schedule, results persistence, points/NRR, playoffs, awards and season rollover end-to-end using saved careers.

### P1 — 3D art and presentation
- No player/stadium 3D model, animation, prefab, material or audio assets are currently present in the audited branch.
- Create/import original or properly licensed player rigs, batting/bowling/fielding/keeper animations, stadiums, crowd, pitch, ball/bat/wickets, UI art, sound and commentary audio.
- Existing graybox/proxy geometry is not final realistic 3D presentation. No official IPL/team/player likeness should ship without the necessary rights.
- Tune mobile camera, touch controls, safe areas, frame pacing, lighting and stadium visibility on Android aspect ratios.

### P0 — Unity and Android validation
- The 73 test files are authored tests, not passing test results.
- Unity compilation, package import, EditMode/PlayMode runs, scene validator, full-match regression, Android ARM64 build and physical-device tests remain unexecuted.
- Add a licensed Unity CI runner for batchmode compilation/tests where available.
- Test offline/airplane mode, saves and recovery, storage, TTS availability, memory, thermal behavior, frame time, battery and low/mid-range devices.
- Produce a signed APK/AAB, repeatable build instructions, versioning and privacy/licensing/attribution notices.

## Next implementation order
1. Complete the branch graph review and create a safe integration branch.
2. Generate and validate the real match scene in Unity Editor; commit the generated scene.
3. Implement the live CPU opponent director and connect it to the M67 command adapter.
4. Complete running AI, fielding/keeper scene wiring and match state transitions.
5. Run Unity compile and all tests; execute 5/10/20-over end-to-end regressions and fix failures.
6. Complete auction, season flow and save/load integration.
7. Add original/licensed 3D assets, animations, audio and UI polish.
8. Build Android ARM64 and validate on real devices, then create a release candidate.

**Release rule:** Do not label IPL LEGENDS finished or fully playable until the generated scene, live CPU gameplay, Unity tests, complete match regressions and Android device validation pass.


## Recheck addendum — M69 source integration
- Added `OfflineCpuOpponentTurnDirector` and wired it into the generated match-scene builder.
- Match bootstrap now marks the away franchise as the CPU opponent, independent of which team bats first.
- CPU bowling submits the M66-selected delivery through `MatchFlowCoordinator.TryStartDelivery`.
- CPU batting submits the M65-selected shot through `MatchInputRouter.SubmitShotCommand`; a projected contact-window estimate gates command timing.
- CPU batter and bowler substitutions now select an unused batter and a quota-eligible bowler from the active XI, then call the existing authoritative match-flow methods.
- M67 scene validation now requires the CPU director and its four serialized references.
- Added one EditMode test for CPU replacement selection and an assertion that bootstrap preserves the away/CPU franchise identity.
- Implementation details and boundaries: `Documentation/M69_OFFLINE_CPU_OPPONENT_TURN_DIRECTOR.md`.

**Still not verified:** the Unity-generated scene has not been rebuilt; the scene validator and tests have not been run; CPU running intent is not implemented; innings-break selection, actual ball/bat timing, Play Mode, full match regression and Android device validation remain outstanding. M69 is source-level integration, not proof of a complete playable match.


## M70–M76 batch recheck addendum
- M70 adds CPU single-run intent after confirmed bat contact, a conservative run policy, and two batter-proxy motion controllers that travel toward the opposite safe crease while the evidence adapter tracks grounding. The destination is latched per attempt to avoid mid-pitch direction reversal.
- M71 adds controlled ball collection/possession components and hand anchors to all eleven generated fielder proxies. Match-flow player tuning now applies selected XI fielding/keeper attributes to the ball-control components.
- M72 carries the human home career through bootstrap and adds a live match autosave controller backed by the existing delivery/result autosave bridge.
- M73 adds purse-validated player contract signing and franchise-scoped player release transactions.
- M74 adds end-of-season player condition/age/contract progression, staff contract expiry and salary-budget release, and season milestone recording.
- M75 adds visible player mannequin blockouts, stadium seating tiers and floodlight tower geometry to the generated scene.
- M76 wires the existing offline Hindi/English Android TTS controller to the match commentary presenter.
- Added EditMode source tests for CPU running decisions and franchise auction/season progression; updated bootstrap coverage for human career retention.
- Added implementation notes: `Documentation/M70_M76_OFFLINE_GAMEPLAY_CAREER_PRESENTATION.md`.

**Still unverified:** Unity compilation and EditMode execution; rebuilding and validating the generated scene; actual physics/crease grounding and runner movement; controlled fielder collection and run-out/catch regression; career autosave on device; Hindi/English offline TTS availability; PlayMode 5/10/20-over matches; Android ARM64 build and physical-device performance. M75 visuals remain procedural blockout geometry, not final production character/stadium assets or animation clips.

## Branch and CI status at this recheck
- Feature branch comparison reports 889 commits ahead and 7 behind `main`; do not merge the stack directly to `main`.
- PR #57 remains open and draft, based on M65.
- Latest PR head has no GitHub Actions workflow runs and no commit status checks. This is not a passing build.
- Main remains untouched.


### M70–M76 implementation refinements
- Human run-button intent now starts the same delivery-scoped running evidence used by CPU running; both batter proxies use the same crease-to-crease movement controllers.
- M71 adds an offline fielder action director. After controlled possession, it targets the nearer wicket during a live run or returns the ball toward the bowler end otherwise. Run-out outcomes still require actual wicket-break and crease evidence.
- M76 now builds a visible commentary overlay with latest line, feed and language indicator in addition to offline Android TTS.
- M68 scene validation now validates serialized arrays by checking their length and each object reference; it does not treat array fields as single object references.
