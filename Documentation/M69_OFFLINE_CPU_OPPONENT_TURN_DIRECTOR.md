# M69 — Offline CPU Opponent Turn Director

## Implemented
- Adds `OfflineCpuOpponentTurnDirector` to the generated match scene builder.
- The validated match bootstrap identifies the away franchise as the offline CPU opponent; the human remains the home franchise.
- CPU bowling chooses a delivery with the existing M66 policy and submits it through `MatchFlowCoordinator.TryStartDelivery`.
- CPU batting chooses a shot with the existing M65 policy and submits it through `MatchInputRouter.SubmitShotCommand`, which feeds the same batting-contact event used by touch input.
- Shot timing is estimated from ball velocity and the configured bat-contact point; a projected miss-distance gate avoids queuing shots for clearly wide trajectories.
- CPU batter and bowler changes use the active XI and existing authoritative `SetNextBatter` / `SetNextBowler` methods.
- Match-flow helpers only expose the active player records and choose unused batters / quota-eligible bowlers; scoring, delivery legality, physics, fielding evidence and adjudication remain authoritative.
- Adds EditMode coverage for replacement-batter and replacement-bowler selection, plus bootstrap CPU-team identity assertion.

## Scene wiring
The M33 scene builder now creates the CPU director and assigns:
- MatchFlowCoordinator
- MatchInputRouter
- BowlingDeliveryLaunchController
- BattingContactController transform as the expected contact point

The match bootstrap assigns the away franchise ID to the director. The M67 scene validator checks the component and all four serialized references.

## Known limits / next work
- CPU running intent and runner decision-making are not yet implemented; CPU shot selection alone does not guarantee completed runs.
- The batting contact time-to-contact estimate is a straight-line velocity projection and needs Play Mode calibration against the actual pitch bounce and collider geometry.
- Human innings-break selection still needs end-to-end verification.
- The generated scene must be rebuilt in Unity Editor, then statically validated, compiled and tested.
- EditMode tests are authored but have not been executed. No Unity compile, PlayMode, full 5/10/20-over match, Android build or device test is claimed.

## Validation boundary
This milestone is a source-level integration. It does not establish that the scene is currently rebuilt or that the CPU opponent can complete a full match on device.
