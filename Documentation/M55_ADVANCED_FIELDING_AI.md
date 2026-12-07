# M55 — Advanced Fielding AI: Keeper Positioning & Interception Roles

## Implemented
- Added a specialist wicketkeeper role to `FieldingPositioningCoordinator`.
- Keeper is excluded from the ordinary nearest-fielder/support-ring selection when at least one other fielder exists.
- The keeper holds a home position behind the striker's stumps, derived from the striker-wicket transform's forward direction and a configurable depth (default 2.5 m).
- When the predicted ground intercept falls within the configurable keeper engagement radius (default 8 m from home), the keeper moves to the predicted intercept; otherwise the keeper returns/holds at home.
- The remaining fielders retain primary-interceptor and support positioning.
- If the keeper is the only valid fielder in the configured array, it remains eligible as the primary interceptor.
- Added observable target-position properties to `FielderChaseController` and EditMode coverage for keeper engagement and primary fielder selection.

## Integration notes
- The fielding XI must contain one `PlayerRole.WicketKeeperBatter` and its order must match the generated rig order.
- The striker wicket transform's forward axis must point toward the field; the keeper home position is calculated behind it.
- This is movement/positioning AI only. It does not automatically collect the ball, break stumps, or adjudicate a dismissal. Existing delivery evidence and `RunOutAdjudicationService` remain authoritative.
- Current fielder rigs remain graybox capsules; animation, diving, keeper glove pose, and polished player models are later presentation work.

## Validation
EditMode tests authored but not run in Unity. Unity compile/import, PlayMode, full-match simulation, Android build and device/APK validation are not claimed.
