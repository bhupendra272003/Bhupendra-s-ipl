# M25 — Impact Player live match bridge

## Included
- Added a preflight callback to the Impact Player selection panel. Match integration can veto a substitution before ImpactPlayerTeamState is mutated.
- Added ImpactPlayerMatchBridge to connect the panel's preflight/applied events to MatchFlowCoordinator.
- MatchFlowCoordinator now validates the live match state before accepting a replacement.
- If the outgoing player is the active striker or non-striker, the coordinator updates the active batter ID/name and replaces the unused batter's active-innings participation so the outgoing player is not incorrectly marked not out.
- If the outgoing player is the active bowler, the coordinator updates bowler identity/name and preserves the new player's independent bowling quota.
- Active bowler replacement is restricted to an over boundary; replacing the current bowler mid-over is rejected.
- Emits PlayerIdentityReplaced so a fielding/animation owner can update the matching fielder rig or other scene references.
- Supports resolving a combined wicket-and-over-end change in either order: batter first or bowler first.
- Added tests for batter replacement statistics, mid-over bowler rejection, over-boundary bowler replacement, bowler-first change order and preflight rejection without mutating team state.

## Scene wiring
1. Keep the ImpactPlayerSelectionPanel references configured as described in M24.
2. Add ImpactPlayerMatchBridge to a scene object.
3. Assign the panel and MatchFlowCoordinator references in the Inspector.
4. Subscribe a fielding/animation manager to MatchFlowCoordinator.PlayerIdentityReplaced and update its player-to-rig mapping for the outgoing/incoming IDs.
5. Call Configure/SetMatchContext only at the actual legal stoppage and provide the same team/match state used by the live match.
6. Verify the team state is synchronized with the live playing XI, active batters, active bowler, and nominated substitutes before enabling the panel.

## Important boundaries
- The match coordinator has one active batting pair and one active bowler. The bridge updates those identities when the replaced player matches one of those roles.
- Other fielding positions, wicketkeeper assignment, batting order, substitute roster visuals, and player animation rigs must subscribe to PlayerIdentityReplaced; the bridge does not guess their scene mapping.
- The Impact Player service's battersWhoHaveBatted state must be populated accurately by the team/innings owner. This bridge does not infer the full batting history from the scene.
- The current coordinator remains a one-innings MonoBehaviour prototype. The separate two-innings MatchSessionCoordinator and tournament flow are not yet wired into this scene component.
- If no preflight bridge is attached, the panel still supports domain-only use; production match scenes should always assign the bridge.

## Validation
Static source review and tests authored only. Unity compilation, EditMode/PlayMode execution, scene wiring, Android build and device profiling have not been run.