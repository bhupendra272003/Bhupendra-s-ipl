# M68 — Match Scene Build and Validation Workflow

## Editor commands
- `IPLLegends → M67 → Build And Validate Match Scene`: invokes the existing deterministic graybox scene builder, then validates the newly opened registered scene.
- `IPLLegends → M67 → Validate Registered Match Scene`: opens the registered scene additively, validates required scene wiring, then closes the additive scene without saving changes.

## Checks performed
- Required match coordinator, bootstrap bridge, roster binder, lifecycle presenter, unified evidence controller, umpire controller, touch HUD, fielding evidence adapter, ball physics, batting/bowling controllers, Canvas, EventSystem and Camera.
- Exactly 11 fielder chase controllers and two wicket-break sensors.
- Critical serialized references on MatchFlowCoordinator and BowlingDeliveryLaunchController.
- Registered match scene enabled in Build Settings.

## Limits
- The validator is static scene wiring validation only. A pass does not prove runtime behavior, physics calibration, CPU opponent behavior, animation quality, score correctness or Android performance.
- A missing reference is reported; the validator does not silently invent or repair scene wiring.
- Run Play Mode and the complete EditMode/PlayMode test suites after scene validation.
