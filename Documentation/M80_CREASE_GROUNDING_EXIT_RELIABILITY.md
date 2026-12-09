# M80 — Crease grounding exit reliability

## Finding
The crease trigger previously reported a batter as ungrounded whenever any child collider exited the approach trigger. A batter may have multiple grounding parts (for example, bat and foot colliders). One part leaving could therefore create a false unsafe-grounding event even while another grounded part remained inside the safe crease zone.

## Changes
- Re-evaluate the batter's complete grounding state on trigger exit instead of forcing an unsafe state.
- Reuse the configured grounding-parts overlap scan so any remaining grounded bat/foot part can preserve safe status.
- Extract the final contact-plus-overlap rule into a small pure policy.
- Add EditMode tests for remaining overlap, no overlap, and proximity without physical ground contact.

## Authority boundary
This only reports physical grounding evidence. Run-out decisions, wicket evidence, innings scoring and dismissal adjudication remain owned by the existing rules and match-flow systems.

## Validation
- Source review completed and updated source re-fetched after commit.
- EditMode tests authored but not executed in Unity.
- Unity compilation, EditMode/PlayMode execution, full match regressions and Android ARM64 build remain pending.
