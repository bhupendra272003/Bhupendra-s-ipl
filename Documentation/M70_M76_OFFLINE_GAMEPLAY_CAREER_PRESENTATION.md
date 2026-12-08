# M70–M76 — Offline gameplay, career, and presentation integration

This batch extends the M69 CPU opponent source integration. All new gameplay code submits evidence/intent through the existing match systems; it does not directly award score or wickets.

## M70 — Running intent and batter movement
- Adds a conservative single-run decision policy using shot timing quality, outgoing speed, wickets lost, nearest fielder clearance and a boundary-likely guard.
- CPU batting evaluates run intent only after a real bat/ball contact event; human run-button intent is also routed into the same delivery-scoped evidence adapter.
- Adds two batter motion controllers to move the graybox batter proxies between the safe crease zones while the evidence adapter reports a live running attempt.
- The runner latches its destination for the duration of an attempt; the evidence adapter remains responsible for counting a completed run from both batters' grounding evidence.
- Adds EditMode tests for the run-intent policy.

**Boundary:** This is one-run-per-contact CPU intent. It is not a full second/third-run decision planner. Runner speed, collider overlap and grounding must be calibrated in Play Mode.

## M71 — Fielding scene integration
- Adds a ball-control component and hand anchor to each of the eleven generated fielder proxies.
- Adds an offline fielder action director: during a live run it targets the nearer wicket after controlled possession; otherwise it returns the ball toward the bowler end. Actual wicket breaks remain physical evidence.
- Enables controlled automatic collection and physical possession/throw evidence through the existing `FielderBallControlController` and `FieldingEvidenceSceneAdapter`.
- Applies selected XI attributes to both chase movement and collection/keeper behavior.
- Extends the scene validator to require eleven chase controllers and eleven controlled fielders.

**Boundary:** Catch control, stump/run-out and relay outcomes still depend on real physics/animation evidence and the existing adjudication path. No automatic wicket award has been added.

## M72 — Career persistence
- Match bootstrap now carries the user's home career alongside the selected teams.
- Adds a match autosave owner that connects `MatchDeliveryCareerAutosaveBridge` to the live `MatchSessionCoordinator`.
- The career save is attempted at match setup, after accepted deliveries and when the match result is finalized/updated.
- Save failures are logged and exposed; the game does not report a successful save when the write fails.

**Boundary:** The autosave bridge persists career/performance/delivery/result snapshots. It does not claim a resumable mid-over physics checkpoint.

## M73 — Offline player auction transactions
- Adds validated player signing against the franchise's remaining player purse.
- Rejects invalid bids, active duplicate contracts and contracts outside the supported one-to-five-season range.
- Adds a release operation that only releases a player contracted to the specified franchise.
- Adds tests for successful signing and insufficient purse rejection.

## M74 — Season progression
- Adds deterministic end-of-season aging, player fitness/fatigue/morale recovery, injury recovery countdown, player contract expiry and staff contract expiry.
- Releases expired staff salary commitments back to the franchise's remaining budget.
- Advances the career season number and records a season-start milestone.
- Adds EditMode coverage for season progression and contract expiry.

**Boundary:** This service is a season-end transaction. A full UI flow for confirming season rollover and negotiating renewals remains a presentation task.

## M75 — Player and stadium blockout presentation
- The generated match scene now builds visible player mannequin blockouts for the two batters, bowler and eleven fielders.
- Adds four-tier stadium seating and floodlight tower geometry to improve scene readability.

**Boundary:** These are procedural graybox primitives, not final licensed/original skinned models, stadium art, textures, motion-captured animations, or optimized production assets. The committed scene still needs to be rebuilt from the editor builder.

## M76 — Offline commentary voice wiring
- Adds a commentary presenter, visible on-screen commentary/feed/language overlay and Android offline text-to-speech controller to the generated match scene.
- Uses the existing offline-only Hindi/English voice availability checks; text commentary remains the fallback.
- Wires commentary into the authoritative match coordinator and extends the scene validator.

**Boundary:** Device-installed offline TTS voice data varies by Android device. Voice playback must be verified on a real Android phone; no external network voice is used.

## M77–M79 — next release gates (not claimed complete)
1. Full source/scene bug recheck, compile and execute all EditMode tests.
2. Rebuild and validate the generated match scene in Unity; then run PlayMode 5/10/20-over matches, innings break, substitutions, run-outs, catches, tournament progression and save/reload regression.
3. Build Android ARM64 APK/AAB, verify offline operation, storage recovery, thermal/performance/memory and touch UX on physical devices.
4. Replace all blockout visuals with production art/animation/audio assets and run final release QA.

No Unity Editor, test runner, Android SDK build or physical device was executed by this source-only GitHub workflow. This batch must remain draft until those gates pass.
