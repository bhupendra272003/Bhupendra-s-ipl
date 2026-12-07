# M37 — Innings Break and Match Result Presentation

## Scope
Adds `M37InningsBreakAndResultPanel`, an inspector-wired Unity UI controller for the two-innings lifecycle introduced in M34–M36.

## Runtime flow
1. Configure the panel with the live `MatchFlowCoordinator`, the second-innings batting roster, and the second-innings bowling roster.
2. When the coordinator enters `FirstInningsAwaitingClose`, the panel displays the first-innings score and target.
3. The user chooses two distinct batters and an opening bowler. Dropdown options come only from the supplied `PlayerRecord` rosters; blank IDs/names and duplicate IDs are discarded.
4. The Start Chase button is enabled only when all three selections are valid. It calls `MatchFlowCoordinator.StartSecondInnings(...)`.
5. When the second innings reaches `SecondInningsAwaitingClose`, the panel calls `FinalizeMatch()` and displays the authoritative `MatchResult` summary and both innings scorelines.

## Inspector wiring
Create two panel roots under the match Canvas:
- Innings break root: first-innings score Text, target Text, three Dropdowns, Start Chase Button, and status Text.
- Match result root: summary Text, first-innings scoreline Text, and second-innings scoreline Text.

Attach this component to a persistent match UI object, assign the fields, then call `Configure` from the match bootstrap once both team rosters and the coordinator exist. Supply the actual opposing team rosters; the panel intentionally does not fabricate roster entries or infer team membership.

## Integration boundary
This commit adds the panel controller and documentation. It does not hand-edit Unity scene YAML or claim that an existing scene prefab is wired. The scene bootstrap must call `Configure` with the correct rosters. The existing coordinator remains the authority for innings transitions and final results.

## Validation status
- Source authored against the current `MatchFlowCoordinator`, `MatchSessionPhase`, `MatchResult`, and `PlayerRecord` APIs.
- Unity compilation, EditMode/PlayMode execution, scene wiring, and Android device validation have not been run in this environment.
