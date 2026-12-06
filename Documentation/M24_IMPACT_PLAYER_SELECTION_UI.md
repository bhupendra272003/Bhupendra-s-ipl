# M24 — Impact Player selection UI controller

## Included
- Adds a Unity uGUI controller with incoming nominated-substitute and outgoing playing-XI dropdowns.
- Builds options from the current match roster and Impact Player team state.
- Previews the season ruleset validation reason and enables Apply only for a valid substitution.
- Calls ImpactPlayerSubstitutionService.Apply at the user's confirmed action.
- Emits SubstitutionApplied with incoming/outgoing players and the decision so the live match/lineup owner can update scene objects.
- Refreshes dropdown options after the state mutation so a used substitute or replaced player cannot remain selectable.
- Keeps the UI local and offline; no server or remote player data.

## Scene setup
1. Add a Canvas panel with two legacy uGUI Dropdown controls, an Apply Button and two Text labels.
2. Attach ImpactPlayerSelectionPanel and assign all five serialized references.
3. Configure it with the season's ImpactPlayerRuleset, the team's ImpactPlayerTeamState, the full local player roster, the legal substitution window, innings number, current over and overs per side.
4. Subscribe to SubstitutionApplied from the match lineup controller. At the appropriate dead-ball boundary, replace the player reference in the live XI, batting/bowling roles, fielding positions and any active camera/animation target.
5. Call Configure again or refresh the panel when the match context changes.

## Integration boundary
The controller commits the domain ImpactPlayerTeamState through the existing rules service and raises an event. It does not itself replace the actual MatchFlowCoordinator batter/bowler references, fielding rig, scorecard roster or animation actors. Those scene systems must subscribe and apply the replacement. It is not yet a completed in-match scene integration.

## Validation
Static source review only. Unity compilation, EditMode/PlayMode tests, prefab/scene wiring, Android build and device testing have not been run.

## M24 hardening pass
- Added a stable placeholder row to both dropdowns so an unselected state cannot accidentally choose the first player.
- Filters missing roster records, already-used substitutes and players already in the XI from incoming choices.
- Filters outgoing choices to current XI members present in the local roster.
- Added explicit RefreshOptions and SetMatchContext entry points for lineup/window changes.
- Added EditMode interaction tests for applying a valid selection, event emission, state replacement and the unconfigured state.
- Added a safe defensive-copy fixture lookup to the tournament engine and corrected the playoff tests to use it rather than calling List.Find on an IReadOnlyList.

## Integration checklist
1. Add a Canvas panel and two legacy uGUI Dropdown controls.
2. Add an Apply Button and two Text controls (eligibility reason and status).
3. Attach ImpactPlayerSelectionPanel and assign the five serialized references.
4. At match setup, call Configure with the season ImpactPlayerRuleset, team's ImpactPlayerTeamState, complete local roster, current substitution window, innings, over number and overs format.
5. Subscribe to SubstitutionApplied from the match lineup owner. Replace the outgoing player in active match roster/fielding/batting references and update the current bowler/batter slot where applicable.
6. Before a new opportunity, call SetMatchContext. Call RefreshOptions after nominations or XI membership changes.

Tests are authored, not executed. Unity compilation, EditMode execution, actual scene wiring, Android build, device testing and airplane-mode verification remain pending.


## Validation hardening added in M24
- The request can include the outgoing PlayerRecord; the rules service verifies its ID and overseas status against the selected XI player, preventing the UI caller from accidentally supplying a mismatched overseas flag.
- Rejects negative/invalid usage counters, negative overseas counts, impossible over numbers, invalid season limits and inconsistent player records.
- The panel passes the outgoing roster record into the rules service and no longer calls Normalize on caller-owned roster objects.
- Player labels safely fall back to player ID/country placeholders when optional display fields are missing.
- Added regression tests for mismatched outgoing player records and impossible over/negative overseas state.
