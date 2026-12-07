# M66 — Combined Batting, Bowling & Fielding Gameplay AI

## Goal
Bring the three on-field disciplines into one coordinated offline gameplay milestone while retaining deterministic decisions and the existing authoritative match pipeline.

## Batting
- Reuses M65 `BattingShotSelectionPolicy` for defensive, ground and loft recommendations based on chase pressure, wickets, opportunity, power and technique.
- Recommendations remain advisory: player touch input, batting timing/contact, ball physics and scoring are not bypassed.

## Bowling
- Adds `BowlingDecisionPolicy`, a deterministic opponent-bowler recommendation using batter aggression/footwork, pace/spin weaknesses, pitch grip, chase pressure, remaining legal balls, wickets and the bowler's configured quota.
- Recommends delivery family, line, length, power, risk and a concise reason.
- Rejects invalid/non-finite inputs and exhausted bowling quotas.
- The existing `BowlingDeliveryLaunchController` remains responsible for physical launch and player-attribute tuning; delivery legality and scoring remain with existing rule services.

## Fielding
- Reuses the M51–M64 fielding stack: predictive positioning, possession-gated collection, catching/keeper paths, physical dive/slide movement, recovery, pressure-aware throws, relay coordination and run-out decision policy.
- Physical collection/throw evidence and wicket/crease adjudication remain authoritative. AI recommendations cannot award dismissals or runs directly.

## Integration and safety
- No network dependency; all policies are deterministic and local.
- No AI policy synthesizes touch input or directly edits score, wickets, innings state or player statistics.
- Existing 1/2/4-over bowling caps remain enforced by the caller and authoritative match rules. The bowling recommendation rejects a bowler who has reached the supplied quota.
- Missing Unity scene references should retain the existing safe fallback paths.

## Validation status
- New bowling policy EditMode tests are authored; M65 batting and M51–M64 fielding tests remain part of the combined regression set.
- Tests have not been executed in Unity in this environment. Unity import/compile, EditMode/PlayMode execution, full-match regression, scene/animation calibration, Android ARM64 build and offline device validation remain required.
