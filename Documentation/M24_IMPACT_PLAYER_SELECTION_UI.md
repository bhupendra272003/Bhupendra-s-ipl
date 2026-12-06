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