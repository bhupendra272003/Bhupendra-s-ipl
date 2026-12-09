# M86 — Crease trigger-exit and run-out PlayMode regression

## Scope
M80 fixed the crease sensor exit path so that one collider leaving an approach trigger does not blindly mark a multi-collider batter unsafe. M86 verifies the trigger-driven transition through the scene sensor and fielding evidence adapter.

## Scenario
- Create a batter Rigidbody, grounding identity, configured foot collider and ground-contact sensor.
- Establish ground contact and overlap the safe crease zone.
- Report initial safe grounding.
- Move the batter and its configured grounding colliders outside both safe crease and approach trigger.
- Allow Unity physics to deliver OnTriggerExit and verify the sensor reports the latest state as unsafe.
- Break the attacked wicket at a later timestamp and verify the adapter can produce a run-out decision using that latest evidence.

## Boundaries
Ground contact is explicitly registered with the sensor for deterministic test setup; trigger enter/exit and safe-zone overlap are driven through Unity physics. This is a controlled blockout test, not final production scene validation or Android device testing.

## Validation
- PlayMode test uses the existing Unity PlayMode test assembly and test framework.
- Test source is authored but has not been executed in Unity.
- Unity compilation, EditMode/PlayMode test results, production collider calibration, full match regression and Android ARM64 build remain pending.
