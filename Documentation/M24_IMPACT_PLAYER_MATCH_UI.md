# M24 — Impact Player selection and match-lineup bridge

## Implemented
- Adds an Inspector-wired uGUI panel for choosing a nominated substitute and current XI player to replace.
- Displays live eligibility feedback and disables Apply until the rules service approves the selection.
- Revalidates at the moment Apply is pressed; a stale UI preview cannot bypass the domain rules.
- Applies the domain substitution once, updates the Impact Player team state, and emits a typed event.
- Adds a scene bridge that forwards approved incoming/replaced player IDs through a UnityEvent and a typed C# event so the active lineup controller can replace player objects and fielding assignments.
- Rebinds button/dropdown listeners during Configure, so panels whose references are supplied dynamically after Awake still respond to user input.
- Tightens stoppage validation: wicket/retirement substitutions require an over in progress; end-of-over entry closes at the configured deadline; wicket/retirement entry is rejected after the deadline.

## Setup
1. Add `ImpactPlayerSelectionPanel` to the match UI.
2. Assign incoming-player dropdown, replaced-player dropdown, Apply button, eligibility text and status text.
3. Call `Configure(rules, teamState, roster, window, inningsNumber, currentOverNumber, oversPerSide)` when the selection screen opens.
4. Update context with `SetMatchContext` whenever the innings/over/stoppage changes.
5. Add `ImpactPlayerMatchBridge`, assign the panel, and wire its `On Lineup Replacement Requested` UnityEvent to the team's lineup controller.
6. The lineup controller must update the actual player GameObjects, fielding positions, active batter/bowler slots and any match-session roster references. The bridge intentionally does not guess which scene objects correspond to player IDs.

## Regression tests authored
- Apply button invokes the selection flow after dynamic runtime configuration.
- Approved substitution updates team state and emits the lineup event.
- Unconfigured panel keeps Apply disabled.
- Wicket/retirement selection is rejected before an over begins.
- Entry is accepted during the configured fourteenth-over window and rejected after the deadline.
- End-of-over selection is rejected at the deadline.

## Important boundary
The rules state and selection UI are connected, and the bridge emits a lineup replacement request. The production match scene's actual player-object/fielding/batter/bowler replacement remains dependent on scene-specific lineup controller wiring. No scene/prefab has been generated or edited in this source-only milestone.

## Validation
Static source review and tests authored only. Unity compilation, EditMode/PlayMode execution, scene wiring, Android build, device interaction and airplane-mode testing have not been run.