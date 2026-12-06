# Match UI, Visual Direction and Touch Controls

## Design target
A premium, broadcast-inspired cricket presentation with readable mobile HUD and a realistic 3D ground. The visual target is realistic sports presentation, not a low-poly/stylized arcade look. Do not use unlicensed IPL broadcast graphics, official logos, player likenesses or team marks.

## Mobile batting controls
1. The player chooses Defensive, Ground or Loft.
2. A swipe on the dedicated direction pad selects one of eight shot directions.
3. Tap TIMING to send a shot command at the exact input time. The match engine—not the UI—resolves timing quality, contact, power, player skill and ball physics.
4. RUN and CANCEL RUN send running intent. The match engine decides safe/unsafe running, fielder throw and run-out outcomes.

Default mapping:
- Swipe right: Point
- Up-right: Cover
- Up: Straight
- Up-left: Mid-on
- Left: Mid-wicket
- Down-left: Square-leg
- Down: Fine-leg
- Down-right: Third-man

A short tap without a directional swipe does not change the selected direction. Default shot direction is straight.

## Mobile bowling controls
1. Select Fast, Swing, Seam, Off-spin or Leg-spin.
2. Drag on the pitch target pad to select line and length.
3. Adjust the power slider.
4. Tap RELEASE to submit the bowling command. The match engine calculates release quality, delivery physics, swing/spin, fatigue and accuracy.

Pitch target coordinates:
- `Line01`: -1 (wide left) to +1 (wide right).
- `Length01`: 0 (yorker/batter end) to 1 (short/bowler end).
- `Power01`: 0 to 1.
- Release time is recorded using unscaled game time so the gameplay layer can compare it against the delivery timing window.

## Unity scene hierarchy (manual Editor setup)
Create a `Match` scene with:
- `MatchRoot`: match engine adapter and scene state.
- `World`: pitch, boundary, stadium, lights, crowd and players.
- `CameraRig`: Cinemachine Brain and gameplay camera(s).
- `Canvas_MatchHUD`: Screen Space - Overlay, Canvas Scaler set to Scale With Screen Size (reference 1920x1080), Graphic Raycaster.
- `EventSystem`: Input System UI Input Module (use the active Input System package).
- `TopScoreBar`: score, wickets, overs, target and required run rate.
- `BattingControls`: left-side direction pad; right-side DEFEND/GROUND/LOFT and TIMING buttons; RUN/CANCEL at lower right.
- `BowlingControls`: pitch target pad, delivery type chips, power slider and RELEASE button.
- `ContextPrompt`: small tutorial hint and selected control feedback.

Do not show batting and bowling panels simultaneously. Enable the relevant panel according to the innings and current player turn. Keep all controls inside Android safe areas and use large touch targets (minimum 48 dp; primary controls preferably 64 dp or larger). Support left-handed layout by swapping control groups, not by changing match-engine coordinates.

## Script wiring
- Add `BattingDirectionPad` to the direction pad Image (Raycast Target enabled).
- Add `BattingControlPanel` to the batting controls root and assign all six buttons and the direction pad.
- Add `BowlingPitchTargetPad` to the pitch target Image (Raycast Target enabled).
- Add `BowlingControlPanel` to the bowling controls root and assign delivery buttons, power Slider, release Button and pitch pad.
- The gameplay/match engine subscribes to `ShotRequested`, `RunIntentChanged` and `DeliveryRequested`. UI commands are requests only; rules, legality and outcomes remain authoritative in the shared match engine.
- Do not connect the UI directly to animation triggers or score values. Route commands through the match engine.

## Free toolchain (no paid dependency)
Already included in the project manifest:
- URP: rendering pipeline.
- Input System: touch/controller input support.
- uGUI: mobile HUD and controls.
- Cinemachine: gameplay camera rigs.
- Unity Test Framework: EditMode tests.

No additional paid plugin is required for this prototype. Unity packages above are free to use with Unity. Blender is a free external tool for original models, UVs, rigging and animation authoring.

Optional free Asset Store resources must be checked for exact Unity 6.3/URP compatibility and license before importing. A free animation pack is not automatically a cricket animation pack. Use original cricket-specific batting, bowling, fielding, wicketkeeping and celebration animation clips for the final realistic result.

## Realism and Android performance strategy
- Model the pitch and stadium to real-world proportions; use high-quality tiling textures and material variation.
- Use baked lighting for stands and static stadium geometry; reserve realtime shadows for key players and the ball.
- Use reflection probes for helmets, pads and glossy kit details.
- Use LOD groups, GPU instancing for crowd/stands, texture atlases and compressed textures.
- Crowd should use lightweight loops and audio layers, not thousands of full-cost animated rigs.
- Use Cinemachine shot profiles for bowler run-up, batter view, ball tracking, boundary, wicket and replay.
- Offer Low / Medium / High graphics presets. Start with a 30 FPS stable baseline on lower-end devices and a 60 FPS target on supported devices; confirm by profiling real Android hardware.
- Do not claim photorealistic quality until real assets, lighting, animation and Android profiling are complete.

## Current milestone status
This commit adds touch-input command contracts and reusable uGUI controls only. It does not create Unity scenes, 3D player/stadium assets, ball physics, animations, the match engine or an APK. Editor compilation and device testing remain required.
