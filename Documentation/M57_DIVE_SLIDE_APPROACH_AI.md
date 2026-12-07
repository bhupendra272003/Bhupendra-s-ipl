# M57 — Dive / Slide Approach AI and Recovery Window

## Scope

M57 adds a bounded close-range movement burst to the existing fielder chase controller. It is an AI movement primitive intended to prepare for a later authored dive/slide animation and recovery state machine.

## Behaviour

- Automatic dive-burst approach is enabled by default and can be disabled per fielder.
- A burst may start only while the fielder is actively chasing, within the configured trigger distance (default 3.2 world units), and after the previous recovery cooldown expires.
- The burst increases horizontal chase movement speed (default 1.8x) for a short bounded duration (default 0.42 seconds).
- A recovery cooldown (default 2.2 seconds) prevents continuous burst activation.
- Both Rigidbody MovePosition and transform-driven prototype movement use the same bounded multiplier.
- The existing stopping-distance and arrival event behaviour is preserved.

## Safety boundaries

- This is not a physical dive, slide tackle, ragdoll, or animation. No vertical displacement, teleportation, ball attachment, or collision override is introduced.
- Ball collection still uses M56 automatic retry and the existing radius/speed checks.
- This movement layer does not create collection evidence and cannot award runs, catches, run-outs, boundaries or stumpings.
- Existing match adjudication and wicket/crease sensors remain authoritative.

## Tests and validation

EditMode policy tests cover active chase, trigger distance, cooldown and non-finite input rejection. Tests have been authored but not executed in Unity. Unity import/compile, animation integration, PlayMode, full-match and Android device validation remain outstanding.
