# M109 — Impact Player match-flow integration

The selection panel can now commit through `ImpactPlayerMatchBridge` into the live `MatchFlowCoordinator`. The coordinator rechecks the rules and stoppage, verifies the supplied team XI matches the active match XI, then updates both the season match state and the active XI in one operation.

The integration supports the start of an innings, an eligible fall-of-wicket or retirement window, and end-of-over substitution. A bowling-capable Impact Player may replace the opening bowler before the first delivery or take over from the current bowler at an over break. It preserves the XI slot, refreshes batter/bowler tuning and fielding assignments, rejects stale team rosters and active-batter replacement, and lets an Impact Player replace the current bowler only at an over break when that player is bowling-capable. At a combined wicket and over break, the flow can complete the bowler change first and still wait for the replacement batter.

## Scene setup

1. Add `ImpactPlayerMatchBridge` to the match UI object.
2. Assign the `ImpactPlayerSelectionPanel` and the active `MatchFlowCoordinator`.
3. Configure the panel with the current season rules, team state, full team roster and legal stoppage context.
4. Ensure the team state contains the same 11 player IDs as the current match XI and identifies the actual batting/bowling team.

If no match coordinator is assigned, the panel retains its earlier rules-only behavior and emits the lineup event for a separate scene owner.

## Automated coverage

EditMode tests cover a successful batting-XI replacement, stale-roster rejection without partial mutation, selection-panel-to-bridge-to-match-coordinator flow, a new bowler's fresh quota after replacing the current bowler at an over break, and bowler-first completion at a combined end-of-over wicket stoppage. Unity CI requires all six regressions.

## Validation boundary

This source integration does not edit or serialize the generated Match scene. Scene Inspector wiring, full two-innings Impact Player availability/state persistence, and Android device validation remain outstanding.