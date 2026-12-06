# M12 — Match Flow & Gameplay Integration

## Goal
M12 adds a deterministic orchestration layer between bowling launch, batting contact, fielder chase, umpire adjudication, innings scoring and the HUD. The InningsScoringEngine remains the sole authority for totals, legal balls, wickets and bowler figures.

## Delivery lifecycle
1. MatchFlowCoordinator.TryStartDelivery checks the innings state, participant changes and the active bowler's legal-ball quota.
2. BowlingDeliveryLaunchController launches the ball; the flow enters BallInFlight.
3. Batting input/contact produces a ShotContactResult; fielders receive the ball target for the current chase prototype.
4. BallSettled moves the flow to AwaitingAdjudication.
5. An umpire/AI calls SubmitAdjudication with DeliveryAdjudicationInput evidence.
6. DeliveryAdjudicator creates a validated DeliveryOutcome; InningsScoringEngine.RegisterDelivery updates the authoritative score.
7. Odd total runs and completed overs rotate strike. Wickets require a replacement batter; completed overs require a new bowler. The next ball is blocked until required changes are complete.
8. The HUD refreshes from the scoring snapshot and player figures.

## Scene wiring
- Add MatchFlowCoordinator to a scene-level MatchFlow GameObject.
- Assign BowlingDeliveryLaunchController, BattingContactController, MatchInputRouter, MatchHudPresenter, ball target Transform and fielder chase controllers.
- Set innings overs to 5, 10 or 20 and target to zero for the first innings.
- Supply active striker, non-striker and bowler IDs/names.
- Route the bowling command through TryStartDelivery; do not bypass the coordinator and call the launcher directly.
- After the ball settles, submit umpire/AI evidence. The system intentionally does not guess wides, no-balls, boundaries, catches or run-outs from incomplete physics evidence.
- After a wicket, call SetNextBatter. After a completed over, call SetNextBowler. If both occur on the same delivery, set the new batter first.
- Ensure an EventSystem and Input System UI module exist, and assign all UI references in the Inspector.

## Limitations
- This is an integration foundation, not a complete playable match. The scene still needs manual wiring and validation.
- No automatic line/foot-fault detection, boundary/fielder-save adjudication, catch/run-out timing or third-umpire logic.
- Run-intent is surfaced but running animation, crease tracking, completed-run detection, short runs and run-outs are not automated.
- Fielders only receive a chase target; pickup, throw, catch and return-to-wicket behaviours remain future work.
- BallSettled is the prototype stop event; tune ground friction/drag and add dead-ball/timeout handling before production.
- Batter replacement is external. Free hits, penalty runs, overthrows and edge cases need further laws-of-cricket coverage.
- No Unity compilation, EditMode execution, PlayMode physics validation, scene wiring, Android build or device profiling has been performed for this PR.

## Validation target
Resolve packages in Unity 6.3, compile assemblies, run EditMode tests, then use a PlayMode test scene to verify a legal delivery, wide, boundary, wicket, over change and innings completion on Android.
