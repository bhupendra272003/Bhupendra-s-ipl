# M78 — Offline fielder decision timing

## Finding
The previous fielder action director configured a decision delay but could throw immediately on the first frame it observed possession. The delay was only included in the cooldown after a successful throw, so the first decision did not honor the configured response time.

## Changes
- Start a fresh decision window when a fielder first obtains possession.
- Honor the configured delay before the first throw decision.
- Keep retry timing separate from the initial reaction delay.
- Reset the pending carrier when possession ends or the delivery is no longer active.
- Add a small pure timing policy with finite-value guards and EditMode regression tests.

## Authority boundary
The director still only requests a physical throw. Ball release evidence, wicket-break evidence, crease grounding, run-out adjudication and scoring remain owned by the existing evidence and rules systems.

## Validation
- Source-level review completed.
- EditMode tests authored but not executed in Unity.
- Unity compilation, EditMode/PlayMode runs, full 5/10/20-over regression and Android ARM64 build remain pending.
- This change is stacked on M77 and must remain draft until the dependency chain is validated.
