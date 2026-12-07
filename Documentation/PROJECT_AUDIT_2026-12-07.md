# IPL LEGENDS — Complete Project Static Audit (2026-12-07)

## Scope and confidence
This is a GitHub source/tree/scene/PR inspection. It is not a Unity compilation, automated test run, playable match test, or Android device QA report. The audit inspected the current M66 feature branch, its predecessor PRs, build settings, scene YAML, gameplay policy/controller references, project packages, asset inventory and milestone documentation.

## Repository state and integration blocker
- Repository: `bhupendra272003/bcr-vyron-ipl`
- Default branch: `main`
- `main` currently contains only the small M1 foundation tree (48 entries in the recursive tree response) and no committed Unity scenes.
- The M66 feature branch contains the larger accumulated implementation (340 tree entries at audit time), including 183 C# source files, 5 committed scenes and 72 EditMode/PlayMode test source files.
- M65 PR #56 is an open draft targeting `feature/m64-runout-decision-ai`.
- M66 PR #57 is an open draft targeting `feature/m65-batting-shot-selection-ai`.
- M64 and M51–M63 are feature branches, not a completed merge into `main`. The stack must be reviewed and integrated in dependency order. Do not merge M65/M66 directly to `main` without reconciling the full branch history.
- No GitHub Actions workflow files or CI runs were found for the feature branch. The latest M66 commit has no reported status checks.

## Repairs committed during this audit
1. Added the missing `BowlingLinePlan.Body` enum value referenced by the short-ball recommendation. Without it, the M66 source does not compile.
2. Added `optionalUnityReferences: [TestAssemblies]` to the EditMode test assembly definition so NUnit test references are configured as a Unity test assembly.
3. Copied the exact approved root-level `bcr logo.png` into `Assets/Resources/BCRGroupLogo.png` and added Unity texture metadata. The branding overlay uses `Resources.Load<Texture2D>("BCRGroupLogo")`; the old root-only asset did not satisfy that path.

## Implemented source foundations (not equivalent to release-ready gameplay)
- Core rulesets and centralized bowler quotas: 5 overs = 1 over per bowler; 10 = 2; 20 = 4.
- Innings scoring, delivery adjudication, match session/two-innings domain lifecycle, result calculation and season performance ledger.
- Franchise/career persistence, local squad registration, Playing XI validation and offline opponent match-bootstrap services.
- Tournament/standings/playoff/Super Over domain services.
- Batting contact, bowling launch/physics, fielding chase/collection/throw/relay/run-out/keeper evidence controllers.
- Text commentary and optional Android text-to-speech bridge.
- Touch-friendly front-end navigation and a BCR branding overlay.
- M65 batting shot-selection and M66 bowling decision policies.

These systems still require Unity import/compile, scene execution and full integration testing.

## Confirmed integration gaps / blockers
### P0 — Project branch integration
- The feature implementation is not in `main`. The M65/M66 draft PR chain currently starts at M64 rather than main.
- Establish a clean integration branch and reconcile the 7-commit divergence from main before any production merge. Preserve the current main branch until the integration is validated.

### P0 — Match scene generation
- `Assets/Scenes/IPLLegends_Match_Blockout.unity` in the repository is still a simple blockout scene. Its YAML contains none of the expected runtime components (MatchFlowCoordinator, MatchBootstrapSceneBridge, MatchLifecycleScreenPresenter, MatchRosterIdentityBinder, fielding integration, batting or bowling controllers).
- `Assets/Editor/M33MatchSceneBuilder.cs` contains the builder that creates and wires these components and writes to the same registered scene path. Run the editor menu item **IPLLegends → M46 → Rebuild Registered Match Blockout Scene**, inspect the generated hierarchy/references, save and commit the generated scene.
- Until that editor-generated scene is committed and play-tested, the front-end's match launch path cannot be considered verified.

### P0 — M66 AI policies are not called by gameplay
- Static reference checks found no use of `BattingShotSelectionPolicy` or `BowlingDecisionPolicy` in `MatchFlowCoordinator`, `BattingContactController`, or `BowlingDeliveryLaunchController`.
- M65/M66 currently provide recommendation policies, not a complete opponent batting/bowling AI. Add a CPU decision/controller layer and connect recommendations to existing input/physics commands without bypassing timing, delivery legality or scoring authority.

### P1 — Gameplay and presentation completion
- The current scene and player/fielder objects are graybox/proxy geometry. The repository has no FBX/OBJ/Blend models, animation clips/controllers, prefabs, materials or audio assets.
- Add original/licensed player rigs, batting/bowling/fielding/keeper animations, stadium/stands/pitch/lighting/crowd, ball/bat/wicket assets, UI art, sound effects and commentary audio. No official IPL/team/player likeness should be shipped without the necessary rights.
- Verify the touch HUD and mobile safe-area behavior on multiple Android aspect ratios.
- Calibrate ball/bat collision, bounce, swing/spin, catches, run timing, throws and fielding movement in real-time play.

### P1 — Franchise and tournament completeness
- Player data is entered manually into local careers; there is no bundled, verified, licensed IPL player catalogue.
- Complete the auction flow: player pool/lots, purse deduction, AI bidding, squad composition, replacement/transfer/retention rules and transaction history.
- Complete season operations: fixture generation, scheduling, match-result persistence, points/NRR consistency, playoffs, awards and season rollover. Domain services exist but must be proven end-to-end with saved careers.

### P1 — Match rules and match loop
- Run the generated scene through both innings for 5/10/20-over formats, all-out, chase completion, tie/Super Over, extras, boundaries, catches, run-outs, stumpings, strike rotation, bowler changes and quota enforcement.
- Confirm the scene bootstrap supplies only the selected team's 11 players and correct opening identities; validate batter replacement and innings-break UI.
- Expand edge-case adjudication and verify current custom rules against the intended release-season rules. DRS/reviews, DLS, rain/abandonment, full dead-ball/overthrow/short-run handling and broadcast/replay polish are not release-verified.

### P0 — Build and quality validation
- No Unity compile, package import, EditMode/PlayMode execution, Android APK/AAB build or physical-device test has been run in this environment.
- Add CI for Unity batchmode compilation and test execution when a licensed Unity CI runner is available.
- Validate Android ARM64 build, offline/airplane-mode operation, storage permissions/save recovery, audio/TTS offline availability, memory, thermal behavior, frame time, battery and low/mid-range devices.
- Produce signed release APK/AAB, versioning, privacy/attribution/licensing notices and a repeatable build guide.

## Validation evidence
- The repository contains 72 test source files, but they are authored tests, not passing test results.
- No GitHub Actions workflow files/status checks were found for the M66 branch.
- The Android manifest only declares package visibility for the Android TTS service; this does not prove the game has been built or run offline.
- The approved BCR logo now exists at the exact Unity Resources path required by the branding overlay.

## Recommended next sequence
1. Reconcile the M51–M66 feature branch stack with main on a dedicated integration branch.
2. Generate, inspect and commit the real match scene from the Unity editor builder.
3. Complete CPU batting/bowling decision controllers and wire them into gameplay.
4. Run Unity compile, all EditMode/PlayMode tests and full 5/10/20-over match regressions; fix every failure.
5. Finish original/licensed art, animation, audio, UI and performance work.
6. Complete auction and end-to-end season persistence.
7. Build and test Android ARM64 on physical devices, then package a release candidate.

Do not label IPL LEGENDS finished or fully playable until these gates pass.
