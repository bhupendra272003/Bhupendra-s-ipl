# M64 — Advanced Run-Out Decision AI

## Scope
M64 adds a deterministic decision policy for a fielder who already has controlled possession. It compares caller-supplied arrival-time estimates for the committing runner, a direct throw, and an optional relay throw.

## Decision rules
- **Direct throw:** selected only when direct arrival plus the configured safety margin is strictly earlier than the runner reaching the crease.
- **Relay throw:** considered only if the direct route is not safe, a relay is available, and relay arrival plus margin is strictly earlier than the runner.
- **Hold ball:** selected when the runner is not committing, or neither route clears the safety margin.

Invalid, negative, NaN, and infinite timing inputs are rejected. Comparisons are deterministic and have no random component.

## Integration contract
The running/animation/scene caller must supply measured or predicted arrival times from its own validated state. M64 does not fabricate batter speed, running commitment, or travel times. The integration method requires a live delivery and fielder possession. Direct throws use the existing pressure-aware throw path; relay throws use the existing M58 relay collection/throw chain.

## Authority and limits
A selected throw is only a physical action/evidence event. M64 does not award a run-out, change batter status, score runs, break a wicket, or bypass crease grounding. Existing wicket-break sensors, batter grounding evidence, and `RunOutAdjudicationService` remain authoritative. Hold-ball returns false from the execution method because no throw was released.

## Validation
EditMode tests cover direct/relay/hold selection, unavailable relay, non-committing runner, and invalid timing. Tests are authored but require Unity Test Runner execution; no Unity compile, PlayMode, or Android build is claimed by this change.
