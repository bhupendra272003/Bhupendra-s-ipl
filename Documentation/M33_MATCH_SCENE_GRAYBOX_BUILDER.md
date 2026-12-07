# M33 Match Scene Graybox Builder

## Purpose
The repository currently has no committed Match scene or prefab hierarchy. The Editor utility at `Assets/Editor/M33MatchSceneBuilder.cs` creates a deterministic graybox scene and serializes references between the existing M33 presentation/evidence components. It is a starting scaffold for Unity Editor integration, not a finished playable match or final visual asset set.

## Generate the scene
1. Open the repository root in Unity 6 LTS and allow package import and C# compilation to finish.
2. In the Unity menu, choose **IPLLegends → M33 → Build Match Scene Graybox**.
3. Confirm replacement if `Assets/Scenes/M33_MatchScene.unity` already exists.
4. Inspect the Console for missing serialized-field warnings.
5. Inspect the generated hierarchy and serialized references before pressing Play.
6. Commit the generated `.unity` scene and Unity-created `.meta` files only after reviewing them.

## Generated hierarchy
- `Environment/Ground` and `Pitch/PitchSurface`: simple collision surfaces on a dedicated `Ground` user layer. The builder creates that layer in `ProjectSettings/TagManager.asset` if it does not already exist; ball and batter ground-contact masks use only this layer, so batters, wickets and other objects are not mistaken for ground.
- `Physics/CricketBall`: Rigidbody, SphereCollider, CricketBallPhysics and BallGroundContactTracker.
- `Physics/BowlerReleasePoint`, `YorkerLandingReference`, `ShortLandingReference`, `PitchRightReference`: bowling launch references.
- `BoundaryEvidence`: one shared BoundaryLineDetector with four child trigger segments. Confirm in Play Mode that trigger callbacks reach the parent Rigidbody/component on the target Unity version.
- `Wickets`: striker and non-striker wicket blockouts with bail transforms and WicketBreakStateSensor components.
- `Players`: two placeholder batter roots with Rigidbody/ground-contact/identity components, a bat contact proxy and one placeholder fielder with chase and animation relay components.
- `MatchSystems`: MatchInputRouter, BowlingDeliveryLaunchController, MatchFlowCoordinator, FieldingEvidenceSceneAdapter and UnifiedMatchSceneEvidenceController.
- Both batting ends receive approach and safe-zone colliders, linked to the same evidence adapter. Wicket sensors are registered in the adapter and unified controller.

## Important limitations
- The builder does not generate a final stadium, realistic player meshes, rigging, animation clips, crowd, audio or polished camera.
- The input router is created without the batting/bowling UI panels. Add the actual control panels and wire their references before expecting touch input.
- Animation relay methods are present, but actual Animation Events and hand/crease/stump physical interactions must be authored and validated on the relevant clips/prefabs.
- The fielder's arrival/chase is not proof of ball possession. Explicit collection and throw-release events must call the relay methods.
- The boundary trigger segments are a graybox perimeter. Validate that child trigger callbacks reach the shared detector; if not, put a detector on each boundary trigger and extend the adapter to aggregate multiple detectors before production use.
- The builder reserves a free user layer named `Ground` and assigns the ground plane/pitch to it. Ball and batter sensors use that dedicated mask; review the generated `TagManager.asset` change and collision matrix.
- Wicket bail/stump thresholds and crease safe-zone dimensions are placeholders and require calibration against the final models and physics scale.
- This tool has been committed as source only. The generated `.unity` scene has not been created or tested here because a Unity Editor is not available in the current environment.
