# M33 — Fielding, Running and Crease Adjudication

## Goal

Close the match-engine gap identified in the M32 roadmap: implement deterministic, testable fielding and running decisions that feed the existing authoritative delivery-adjudication and innings-scoring pipeline. This milestone is a domain foundation first; Unity scene wiring and Android playability remain separate acceptance gates.

## Non-negotiable architecture

- Keep cricket rules independent of MonoBehaviour, Animator, Rigidbody and scene objects.
- Treat physics and animation as evidence providers only. They must never award runs or wickets directly.
- Resolve each delivery exactly once through the canonical match-flow path.
- Preserve the existing configurable 5/10/20-over formats and bowler caps (1/2/4 overs per bowler).
- Keep all runtime functionality offline; no network services or remote assets.
- Do not change the protected `main` branch directly. Develop on this feature branch and review via draft PR.

## Scope

### 1. Running between wickets
- Model both batters, their ends, ground/safe status and the current running attempt.
- Support start, turn, complete, cancel and return-to-ground transitions.
- Count completed runs only when both batters have safely reached the opposite ends.
- Track the number of completed runs separately from attempted runs.
- Rotate strike from completed runs and over completion in one authoritative rules path.

### 2. Crease and run-out adjudication
- Represent crease crossings as timestamped evidence for each batter.
- On a broken-wicket event, identify the end being attacked and the batter who must make that ground.
- Award a run-out only when the relevant batter is short of the ground at the adjudication instant, supported by explicit same-delivery evidence strictly before the wicket-break instant, and the dismissal is legally available.
- Prevent duplicate run-outs and reject stale wicket-break evidence from a prior delivery.
- Keep dismissal eligibility and credited bowler statistics in the cricket rules layer.

### 3. Fielding and ball recovery
- Define fielding actions such as approach, collect, relay and throw as domain-neutral commands/events.
- Let Unity AI, animation and physics produce evidence (fielder identity, ball state, contact, throw and wicket-break timestamps).
- Do not teleport fielders or balls in the rules layer.
- Make fielding outcomes deterministic when supplied the same ordered evidence.

### 4. Catch adjudication
- Require valid fielder control before the ball touches the ground.
- Reject catches after a boundary event or invalid delivery state where the Laws/ruleset disallow the dismissal.
- Separate catch evidence from the final dismissal decision.
- Record the fielder and dismissal type for the scorecard.

### 5. Match-flow integration
- Route running, catch and run-out evidence through the existing delivery state machine.
- Enforce a single terminal outcome per delivery.
- Emit canonical match events for scorecard, commentary, player statistics and save systems.
- Persist accepted delivery metadata and the season performance ledger locally without introducing a second scoring or event bus.
- Preserve Super Over and abandoned-match handling already introduced in M32.

## Suggested implementation boundaries

Use the existing repository namespaces and naming conventions after inspecting the current M32 branch. Avoid introducing duplicate scoring engines or parallel event buses. Add small domain services/value objects for running state, crease evidence, fielding evidence and dismissal resolution only where the current codebase lacks equivalent types.

## EditMode acceptance tests

- A run is counted only after both batters complete the exchange.
- An attempted run cancelled before completion adds no run.
- An odd number of completed runs changes strike exactly once.
- An over-end change rotates strike after any required incoming batter is installed.
- A wicket on the final ball of an over transitions through batter and bowler change gates without losing the incoming batter's end.
- A batter grounded behind the relevant crease is safe when the wicket is broken.
- A batter short of the relevant crease can be run out when all dismissal conditions are met.
- A wicket-break event for the wrong end cannot dismiss the other batter.
- Duplicate or stale wicket-break evidence cannot produce a second dismissal.
- A catch completed before ground contact can be adjudicated; after-ground contact cannot.
- A boundary event prevents a later catch/run-out event from overwriting the delivery result.
- The delivery pipeline produces one score update and one terminal outcome.
- Manual input and AI-generated evidence use the same adjudication services.
- Existing bowling quotas and Super Over result integration remain unchanged.

## Current implementation boundary

The feature branch now contains the deterministic running/crease/catch domain, a delivery-scoped terminal guard, and a FieldingDeliveryPipeline that sends catch/run-out outcomes through the existing DeliveryAdjudicator. MatchFlowSessionBridge connects the pipeline to MatchFlowStateMachine and MatchSessionCoordinator, so accepted deliveries update the authoritative innings and PlayerPerformanceLedger once. MatchSessionCoordinator publishes MatchDeliveryEvent with the unique delivery ID after score and ledger updates, with observer failures isolated from committed scoring. BatterRunningState supplies the striker and completed runs, tracks strike changes, and supports dismissed-batter replacement plus over-end rotation. The existing Unity MatchFlowCoordinator now exposes SubmitFieldingAdjudication, routing fielding-resolved outcomes through its existing score, player ledger, HUD, commentary and batter/bowler change handling. The delivery-start striker/non-striker are preserved separately from their post-run positions, so completed runs are credited to the batter who faced the ball while run-outs use the batter occupying the attacked end. Twenty-eight EditMode tests are authored, including live coordinator catch and run-out integration. A Unity `FieldingEvidenceSceneAdapter` now collects delivery-scoped run starts, fielder collection/throw signals, catch-control signals, confirmed wicket-break signals, boundary events and crease-grounding evidence, and submits them only after `MatchFlowCoordinator` reports the ball settled. `BallGroundContactTracker` publishes the first ground-contact timestamp so a catch can be rejected when the ball touched ground before control. Six adapter PlayMode tests cover delivery-state gating, automatic adapter initialization from match-flow state, completed-run evidence flowing through the live coordinator, rejection of unconfirmed wicket breaks, confirmed fielder collection/throw signals and four/six boundary classification. Three new PlayMode tests cover the batter crease sensor stack: grounded/unsafe/safe transitions, duplicate suppression, multiple simultaneous ground contacts and invalid adapter/identity rejection. `BatterGroundContactSensor` tracks actual collision contacts on configured ground layers; `BatterGroundingIdentity` binds a batter ID to bat/foot colliders; `BatterCreaseGroundingSensor` reports state changes while a batter is in the crease approach trigger and checks physical overlap with the safe-zone collider. Two additional PlayMode tests cover the Unity `FieldingEvidenceAnimationRelay`, including delivery-scoped run, collection, throw, catch, wicket-break and crease-grounding event forwarding plus safe rejection when references are missing. `WicketBreakStateSensor` adds two more PlayMode tests: confirmed bail displacement creates a delivery-scoped wicket-break record linked to the last fielder who collected/threw the ball, while an unassociated impact/movement cannot create evidence. The adapter accepts an array of sensors so either batting end can be adjudicated. The adapter exposes explicit collection and throw callbacks, automatically starts delivery evidence when `MatchFlowCoordinator` enters `BallInFlight`, reads the active batter identities from that coordinator, and consumes the existing `BoundaryLineDetector` classification; the fielder chase controller's arrival event is intentionally treated as proximity only. These tests are authored but have not been executed. `FieldingEvidenceAnimationRelay` now exposes Animation Event entry points: `AnimationEvent_StartRun`, `AnimationEvent_ConfirmCollection`, `AnimationEvent_ReleaseThrow`, `AnimationEvent_SecureCatch`, `AnimationEvent_ConfirmWicketBreak(bool)` and `AnimationEvent_ReportCreaseGrounding(bool)`. Attach it to the relevant batter/fielder animation roots, assign the evidence adapter and identity/end fields, assign the ball Transform for collection/throw, and place events on the actual movement/possession/release/grounding frames. `WicketBreakStateSensor` is the preferred wicket-break source: assign the bail A/bail B/stump transforms, attacked end and tuned displacement/rotation thresholds; the adapter resets its baseline for every delivery and associates a confirmed break with the latest fielder collection/throw. Its transform thresholds must be calibrated against the final wicket prefab and physics. `AnimationEvent_ConfirmWicketBreak(bool)` remains an explicit relay for another verified bail/stump separation sensor. Do not call it from `WicketImpactDetector.BallHitWicket`. These methods are relay entry points, not physical sensors by themselves. Actual Inspector references and verified stump/bail and batter-crease trigger relays are still required; the adapter deliberately does not infer a catch from fielder proximity or a wicket break from impact alone. Canonical offline career autosave is now connected: `MatchSessionCoordinator` publishes `MatchCompleted` when the second innings closes and `MatchResultUpdated` when a tied result is resolved by a Super Over. `MatchDeliveryCareerAutosaveBridge` subscribes to accepted delivery, completion and result-update events and writes the latest delivery metadata, season `PlayerPerformanceLedgerSnapshot` and match result through the existing atomic `CareerSaveService`. Observer failures are isolated from scoring, and save failures are reported without claiming success. Two EditMode autosave tests, six adapter PlayMode tests, two animation-relay PlayMode tests, two wicket-break sensor PlayMode tests and three crease-grounding PlayMode tests are authored but unexecuted. This is not a resumable innings checkpoint: the current scoring engine does not export all ball-by-ball and active-player state required to reconstruct a live innings. Physical sensor Inspector wiring, final crease geometry/ground-layer calibration, scene wiring, Unity test execution and Android validation remain pending.

## Scene relay wiring contract

- Assign the scene's `MatchFlowCoordinator`, ball `BallGroundContactTracker` and `BoundaryLineDetector` references to `FieldingEvidenceSceneAdapter` in the Inspector. The adapter begins a unique delivery record when the coordinator enters `BallInFlight` and reads the active striker/non-striker IDs from the coordinator.
- Connect the RUN input/animation event to `ReportRunStarted`. On each batter root, add `BatterGroundContactSensor` with a Rigidbody and the ground collision layer mask; add `BatterGroundingIdentity` with the stable batter ID, contact sensor and the bat/foot colliders that can legally establish ground. Place one `BatterCreaseGroundingSensor` on each end's approach trigger, assign the adapter, attacked end and a smaller safe-behind-crease collider. Make the approach trigger cover the batter's final approach and the safe zone match the actual crease geometry. The sensor records only transitions between grounded-safe and not-grounded-safe; it does not infer safety from proximity alone.
- Connect fielder-hand controlled pickup and throw-release events to `ReportFielderCollection` and `ReportFielderThrow`. Do not use `FielderChaseController.ReachedBallArea` as proof of possession.
- Connect catch-control only after the fielder demonstrably secures the ball. Ball ground contact is captured automatically by the assigned tracker.
- Assign `WicketBreakStateSensor` bail/stump transforms and thresholds; the sensor reports only after configured bail/stump displacement or rotation is observed and a fielder identity has been established by collection/throw. `WicketImpactDetector.BallHitWicket` alone is impact evidence, not proof that the wicket was broken.
- The assigned `BoundaryLineDetector` supplies the four/six classification automatically. After `BallSettled`, pass the umpire's non-fielding delivery inputs to `SubmitAfterBallSettled`; it forwards the collected evidence to `MatchFlowCoordinator.SubmitFieldingAdjudication`.

These relay connections are still editor work because this repository currently contains no committed match scene/prefab hierarchy to bind against. Keep each relay delivery-scoped and do not allow animation events from a prior ball to report into the next delivery.

## Offline delivery autosave boundary

- `MatchDeliveryCareerAutosaveBridge` listens to the canonical `DeliveryRegistered` event and writes the latest accepted delivery, season performance snapshot and match result into the active local `CareerSave`.
- `MatchCompleted` fires when the second innings closes; `MatchResultUpdated` fires when a completed tied result is augmented by the Super Over outcome.
- The save uses the existing atomic `CareerSaveService` JSON slot and backup behavior. Disk-save failures are surfaced to subscribers and never roll back an already accepted delivery.
- The saved latest-delivery record is audit/checkpoint metadata only. Full live-innings resume remains out of scope until the scoring engine exports sufficient state to reconstruct the innings, current batters, bowler quota and delivery sequence.

## Unity and Android acceptance gates

- Wire fielder, wicket, crease and ball-evidence adapters in a dedicated match scene.
- Validate animation/physics timing against authoritative domain timestamps.
- Run EditMode and PlayMode suites in the project's Unity 6 LTS editor.
- Build and test on an Android ARM64 device in airplane mode.
- Profile allocation, CPU and frame time with a full 11-player field.
- Do not mark M33 complete until the tests and Android scene checks pass.

## Out of scope

- New auction, franchise, player-database or tournament features.
- Online multiplayer, cloud saves or remote AI.
- Licensed IPL team marks, player likenesses or broadcast assets.
- Claiming a complete playable cricket game before full match, tournament and career loops are validated.


## Unified Match Scene Evidence Controller (composition layer)

`UnifiedMatchSceneEvidenceController` is the scene-facing composition root for the M33 evidence stack. Assign one `MatchFlowCoordinator` and one `FieldingEvidenceSceneAdapter`, exactly two `BatterCreaseGroundingSensor` components (Striker and NonStriker), exactly two configured `WicketBreakStateSensor` components (Striker and NonStriker), and the batter/fielder `FieldingEvidenceAnimationRelay` components. The controller validates that both batting ends are represented once, each crease sensor has its safe-zone collider, both wicket sensors are also registered on the shared adapter, and every relay/sensor points to that same adapter. It reports actionable configuration errors instead of attempting to repair scene references silently.

The controller subscribes to `MatchFlowCoordinator.StateChanged` idempotently and unsubscribes on disable. When the match flow reaches `AwaitingAdjudication` after the ball-settled event, it raises `DeliveryReadyForUmpireInput`; the caller must still supply the umpire/AI `DeliveryAdjudicationInput` through `TrySubmitSettledDelivery`. This intentional boundary prevents the scene controller from guessing batter runs, extras, or boundary calls. The adapter remains the only path from physical evidence to authoritative scoring. No committed Match scene exists yet, so this component is a reusable composition/validation layer but still requires Inspector wiring and Unity physics validation.
