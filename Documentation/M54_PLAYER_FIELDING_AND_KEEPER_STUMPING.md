# M54 — Player Fielding Attributes & Wicketkeeper Stumping

## Delivered
- Connected generated fielding rigs to the selected fielding XI through `FieldingSceneIntegration.ConfigurePlayers`.
- Added `FielderBallControlController.ConfigurePlayer(PlayerRecord)`, binding player identity, throw accuracy and specialist keeper ratings.
- Throw accuracy now comes from saved `PlayerAttributes.accuracy` (0–100) when a roster record is supplied.
- Wicketkeeper role is recognized from `PlayerRole.WicketKeeperBatter`.
- Wicketkeeping rating tunes collection radius (0.90×–1.30×), controlled pickup speed tolerance (0.85×–1.25×), and release speed (0.90×–1.15×).
- Added keeper-only `TryStumpAt` and integration-level `TryStumping`, directing a possessed ball to the striker's wicket.
- `MatchFlowCoordinator` optionally refreshes generated rig profiles from the active bowling XI during its existing player-tuning refresh.
- Added EditMode coverage for rating ranges, neutral fallbacks, XI binding and keeper role recognition.

## Adjudication boundary
A stumping uses the same delivery-scoped physical wicket-break and crease-grounding evidence as a run-out. The keeper is recorded as the responsible fielder by the existing evidence adapter. `RunOutAdjudicationService` remains authoritative; proximity, an animation, or ball impact alone cannot award a wicket.

## Scene setup
- Assign the optional `FieldingSceneIntegration` reference on `MatchFlowCoordinator`.
- Build the 11 generated rigs before player tuning is applied.
- The selected fielding XI array order must correspond to generated fielder-anchor order. The keeper's XI slot must therefore map to the intended keeper anchor.
- Assign the striker-end wicket transform and configure its `WicketBreakStateSensor` with `BattingEnd.Striker`.
- Configure the striker-end crease sensor and batter grounding identity so safe/unsafe grounding evidence is reported for the active batter.

## Validation
Tests authored but not executed in Unity. Unity compile/import, physics playthrough, Android build and device/APK validation are not claimed.
