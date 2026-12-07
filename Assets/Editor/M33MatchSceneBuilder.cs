#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using IPLLegends.Presentation;
using IPLLegends.Rules;

namespace IPLLegends.EditorTools
{
    /// <summary>
    /// Creates a deterministic, editable M33 match-scene blockout and wires the existing
    /// presentation/evidence components. Generated geometry is a graybox, not final art.
    /// </summary>
    public static class M33MatchSceneBuilder
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/M33_MatchScene.unity";
        private const int DefaultLayer = 0;

        [MenuItem("IPLLegends/M33/Build Match Scene Graybox")]
        public static void BuildMatchScene()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Replace M33 Match Scene?",
                    "The generated scene already exists. Replace it with a fresh graybox?", "Replace", "Cancel"))
                return;

            int groundLayer = EnsureGroundLayer();
            if (groundLayer < 0)
            {
                EditorUtility.DisplayDialog("Ground layer unavailable",
                    "No free user layer was available for the dedicated Ground layer. Free a user layer and try again.", "OK");
                return;
            }

            if (!AssetDatabase.IsValidFolder(SceneFolder))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject root = new GameObject("M33_MatchScene");
            // Keep the hierarchy inactive while components are added and serialized references are assigned.
            // This prevents OnEnable/Awake from running against half-configured scene objects.
            root.SetActive(false);
            GameObject environment = Child(root, "Environment");
            GameObject pitch = Child(root, "Pitch");
            GameObject wickets = Child(root, "Wickets");
            GameObject players = Child(root, "Players");
            GameObject physics = Child(root, "Physics");
            GameObject systems = Child(root, "MatchSystems");

            CreatePrimitive("Ground", PrimitiveType.Cube, environment.transform,
                new Vector3(0f, -0.2f, 0f), new Vector3(90f, 0.4f, 90f), groundLayer);
            CreatePrimitive("PitchSurface", PrimitiveType.Cube, pitch.transform,
                new Vector3(0f, 0.015f, 0f), new Vector3(3.05f, 0.03f, 20.12f), groundLayer);

            Transform strikerWicket = CreateWicket("StrikerEnd_Wicket", wickets.transform, new Vector3(0f, 0f, 9.0f));
            Transform nonStrikerWicket = CreateWicket("NonStrikerEnd_Wicket", wickets.transform, new Vector3(0f, 0f, -9.0f));

            GameObject ballObject = CreatePrimitive("CricketBall", PrimitiveType.Sphere, physics.transform,
                new Vector3(0f, 1.8f, -8.3f), Vector3.one, DefaultLayer);
            SphereCollider ballCollider = ballObject.GetComponent<SphereCollider>();
            ballCollider.radius = 0.5f;
            Rigidbody ballBody = ballObject.AddComponent<Rigidbody>();
            ballBody.mass = 0.16f;
            ballBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            CricketBallPhysics ball = ballObject.AddComponent<CricketBallPhysics>();
            BallGroundContactTracker groundTracker = ballObject.AddComponent<BallGroundContactTracker>();
            SetLayerMask(groundTracker, "groundLayers", 1 << groundLayer);

            Transform batterPlane = Marker("BatterPlane_Reference", pitch.transform, new Vector3(0f, 1f, 8.0f));
            Transform batterWaist = Marker("BatterWaist_Reference", pitch.transform, new Vector3(0f, 1.0f, 8.0f));
            Transform batterHead = Marker("BatterHead_Reference", pitch.transform, new Vector3(0f, 1.8f, 8.0f));
            M33DeliveryLegalitySceneSensor legalitySensor =
                ballObject.AddComponent<M33DeliveryLegalitySceneSensor>();
            SetObject(legalitySensor, "ball", ballObject.transform);
            SetObject(legalitySensor, "batterPlane", batterPlane);
            SetObject(legalitySensor, "batterWaistReference", batterWaist);
            SetObject(legalitySensor, "batterHeadReference", batterHead);
            SetObject(legalitySensor, "groundContact", groundTracker);

            GameObject boundary = Child(root, "BoundaryEvidence");
            BoxCollider boundaryRootCollider = boundary.AddComponent<BoxCollider>();
            boundaryRootCollider.enabled = false;
            Rigidbody boundaryBody = boundary.AddComponent<Rigidbody>();
            boundaryBody.isKinematic = true;
            BoundaryLineDetector boundaryDetector = boundary.AddComponent<BoundaryLineDetector>();
            AddBoundaryTrigger(boundary.transform, "Boundary_North", new Vector3(0f, 1f, 26f), new Vector3(54f, 2f, 0.5f));
            AddBoundaryTrigger(boundary.transform, "Boundary_South", new Vector3(0f, 1f, -26f), new Vector3(54f, 2f, 0.5f));
            AddBoundaryTrigger(boundary.transform, "Boundary_East", new Vector3(26f, 1f, 0f), new Vector3(0.5f, 2f, 54f));
            AddBoundaryTrigger(boundary.transform, "Boundary_West", new Vector3(-26f, 1f, 0f), new Vector3(0.5f, 2f, 54f));

            Transform release = Marker("BowlerReleasePoint", physics.transform, new Vector3(0f, 1.8f, -8.3f));
            Transform yorker = Marker("YorkerLandingReference", pitch.transform, new Vector3(0f, 0.05f, 7.4f));
            Transform shortLength = Marker("ShortLandingReference", pitch.transform, new Vector3(0f, 0.05f, 5.6f));
            Transform pitchRight = Marker("PitchRightReference", pitch.transform, Vector3.zero);

            GameObject launcherObject = new GameObject("BowlingDeliveryLauncher");
            launcherObject.transform.SetParent(systems.transform, false);
            BowlingDeliveryLaunchController launcher = launcherObject.AddComponent<BowlingDeliveryLaunchController>();
            SetObject(launcher, "ball", ball);
            SetObject(launcher, "releasePoint", release);
            SetObject(launcher, "yorkerEnd", yorker);
            SetObject(launcher, "shortEnd", shortLength);
            SetObject(launcher, "pitchRightReference", pitchRight);

            GameObject inputObject = new GameObject("MatchInputRouter");
            inputObject.transform.SetParent(systems.transform, false);
            MatchInputRouter inputRouter = inputObject.AddComponent<MatchInputRouter>();
            GameObject battingPanelObject = new GameObject("BattingControlPanel");
            battingPanelObject.transform.SetParent(systems.transform, false);
            BattingControlPanel battingPanel = battingPanelObject.AddComponent<BattingControlPanel>();
            GameObject bowlingPanelObject = new GameObject("BowlingControlPanel");
            bowlingPanelObject.transform.SetParent(systems.transform, false);
            BowlingControlPanel bowlingPanel = bowlingPanelObject.AddComponent<BowlingControlPanel>();
            SetObject(inputRouter, "battingPanel", battingPanel);
            SetObject(inputRouter, "bowlingPanel", bowlingPanel);

            BattingContactController battingContact = CreateBat(players.transform, inputRouter);

            GameObject striker = CreateBatter("Striker", "batter_01", players.transform,
                new Vector3(0f, 0f, 8.15f), groundLayer);
            GameObject nonStriker = CreateBatter("NonStriker", "batter_02", players.transform,
                new Vector3(0f, 0f, -8.15f), groundLayer);

            SetArray(legalitySensor, "batAndBatterColliders", new Object[]
            {
                battingContact.GetComponent<Collider>(),
                striker.GetComponentInChildren<Collider>(),
                nonStriker.GetComponentInChildren<Collider>()
            });

            GameObject bowlerFoot = new GameObject("BowlerFrontFoot_Proxy");
            bowlerFoot.transform.SetParent(players.transform, false);
            bowlerFoot.transform.position = new Vector3(0f, 0.10f, -9.35f);
            Rigidbody bowlerFootBody = bowlerFoot.AddComponent<Rigidbody>();
            bowlerFootBody.isKinematic = true;
            BoxCollider bowlerFootCollider = bowlerFoot.AddComponent<BoxCollider>();
            bowlerFootCollider.size = new Vector3(0.24f, 0.16f, 0.42f);
            GameObject soleProbe = new GameObject("SoleGroundProbe");
            soleProbe.transform.SetParent(bowlerFoot.transform, false);
            soleProbe.transform.localPosition = new Vector3(0f, -0.09f, 0f);

            GameObject frontFootLine = new GameObject("FrontFoot_NoBallLine");
            frontFootLine.transform.SetParent(pitch.transform, false);
            frontFootLine.transform.localPosition = new Vector3(0f, 0.55f, -9.0f);
            BoxCollider frontFootLineCollider = frontFootLine.AddComponent<BoxCollider>();
            frontFootLineCollider.isTrigger = true;
            frontFootLineCollider.size = new Vector3(2.4f, 1.1f, 0.5f);
            M33FrontFootLineTrigger frontFootTrigger =
                frontFootLine.AddComponent<M33FrontFootLineTrigger>();
            SetObject(frontFootTrigger, "legalitySensor", legalitySensor);
            SetObject(frontFootTrigger, "designatedFrontFoot", bowlerFootCollider);
            SetObject(frontFootTrigger, "soleGroundProbe", soleProbe.transform);
            SetLayerMask(frontFootTrigger, "groundLayers", 1 << groundLayer);

            Vector3[] fielderSpawnPositions =
            {
                new Vector3(18f, 0.9f, 0f),
                new Vector3(10f, 0.9f, 15f),
                new Vector3(0f, 0.9f, 20f),
                new Vector3(-10f, 0.9f, 15f),
                new Vector3(-18f, 0.9f, 0f),
                new Vector3(-10f, 0.9f, -15f),
                new Vector3(0f, 0.9f, -20f),
                new Vector3(10f, 0.9f, -15f),
                new Vector3(-5f, 0.9f, 5f),
                new Vector3(5f, 0.9f, 5f),
                new Vector3(0f, 0.9f, -5f)
            };
            FielderChaseController[] fieldingControllers = new FielderChaseController[11];
            Transform[] fieldingPositions = new Transform[11];
            FieldingEvidenceAnimationRelay[] fielderRelays = new FieldingEvidenceAnimationRelay[11];
            for (int i = 0; i < fieldingPositions.Length; i++)
            {
                GameObject fielder = new GameObject("Fielder_" + (i + 1).ToString("00"));
                fielder.transform.SetParent(players.transform, false);
                fielder.transform.position = fielderSpawnPositions[i];
                Rigidbody fielderBody = fielder.AddComponent<Rigidbody>();
                fielderBody.isKinematic = true;
                CapsuleCollider fielderCollider = fielder.AddComponent<CapsuleCollider>();
                fielderCollider.height = 1.8f;
                FielderChaseController chase = fielder.AddComponent<FielderChaseController>();
                SetObject(chase, "ballTarget", ball.transform);
                SetObject(chase, "body", fielderBody);
                fieldingControllers[i] = chase;
                fieldingPositions[i] = fielder.transform;
            }

            WicketBreakStateSensor strikerWicketSensor = strikerWicket.gameObject.AddComponent<WicketBreakStateSensor>();
            SetObject(strikerWicketSensor, "bailA", strikerWicket.Find("Bail_A"));
            SetObject(strikerWicketSensor, "bailB", strikerWicket.Find("Bail_B"));
            SetObject(strikerWicketSensor, "stumpRoot", strikerWicket.Find("Stumps"));
            SetEnum(strikerWicketSensor, "attackedEnd", (int)BattingEnd.Striker);

            WicketBreakStateSensor nonStrikerWicketSensor = nonStrikerWicket.gameObject.AddComponent<WicketBreakStateSensor>();
            SetObject(nonStrikerWicketSensor, "bailA", nonStrikerWicket.Find("Bail_A"));
            SetObject(nonStrikerWicketSensor, "bailB", nonStrikerWicket.Find("Bail_B"));
            SetObject(nonStrikerWicketSensor, "stumpRoot", nonStrikerWicket.Find("Stumps"));
            SetEnum(nonStrikerWicketSensor, "attackedEnd", (int)BattingEnd.NonStriker);

            GameObject adapterObject = new GameObject("FieldingEvidenceSceneAdapter");
            adapterObject.transform.SetParent(systems.transform, false);
            FieldingEvidenceSceneAdapter adapter = adapterObject.AddComponent<FieldingEvidenceSceneAdapter>();
            M33CompetitionRuleEvidenceSceneBridge competitionRuleBridge =
                systems.gameObject.AddComponent<M33CompetitionRuleEvidenceSceneBridge>();
            SetObject(competitionRuleBridge, "legalitySensor", legalitySensor);
            M33CompetitionRuleObservationRelay ruleObservationRelay =
                systems.gameObject.AddComponent<M33CompetitionRuleObservationRelay>();
            SetObject(ruleObservationRelay, "evidenceAdapter", adapter);
            Transform fieldingCircleCenter = Marker("FieldingCircle_Center", environment.transform, Vector3.zero);
            M33FieldingRestrictionSceneSensor fieldingRestrictionSensor =
                systems.gameObject.AddComponent<M33FieldingRestrictionSceneSensor>();
            SetObject(fieldingRestrictionSensor, "circleCenter", fieldingCircleCenter);
            SetArray(fieldingRestrictionSensor, "fielderPositions", new Object[]
            {
                fieldingPositions[0], fieldingPositions[1], fieldingPositions[2],
                fieldingPositions[3], fieldingPositions[4], fieldingPositions[5],
                fieldingPositions[6], fieldingPositions[7], fieldingPositions[8],
                fieldingPositions[9], fieldingPositions[10]
            });
            SetObject(fieldingRestrictionSensor, "observationRelay", ruleObservationRelay);
            M33FieldingPhaseRuleProvider fieldingPhaseRules =
                systems.gameObject.AddComponent<M33FieldingPhaseRuleProvider>();
            SetObject(adapter, "competitionRuleBridge", competitionRuleBridge);
            SetObject(adapter, "ballGroundContact", groundTracker);
            SetObject(adapter, "legalitySensor", legalitySensor);
            SetObject(adapter, "boundaryDetector", boundaryDetector);
            SetArray(adapter, "wicketBreakSensors", new Object[] { strikerWicketSensor, nonStrikerWicketSensor });

            BatterCreaseGroundingSensor strikerCrease = CreateCreaseSensor("StrikerEnd_CreaseEvidence",
                pitch.transform, new Vector3(0f, 0.5f, 9.0f), BattingEnd.Striker, adapter);
            BatterCreaseGroundingSensor nonStrikerCrease = CreateCreaseSensor("NonStrikerEnd_CreaseEvidence",
                pitch.transform, new Vector3(0f, 0.5f, -9.0f), BattingEnd.NonStriker, adapter);

            FieldingEvidenceAnimationRelay strikerRelay = AddRelay(striker, adapter, null, "batter_01");
            FieldingEvidenceAnimationRelay nonStrikerRelay = AddRelay(nonStriker, adapter, null, "batter_02");
            for (int i = 0; i < fielderRelays.Length; i++)
            {
                GameObject fielderObject = fieldingPositions[i].gameObject;
                fielderRelays[i] = AddRelay(fielderObject, adapter, ball.transform, null);
                SetPrivateString(fielderRelays[i], "fielderId", "fielder_" + (i + 1).ToString("00"));
            }

            GameObject matchObject = new GameObject("MatchFlowCoordinator");
            matchObject.transform.SetParent(systems.transform, false);
            MatchFlowCoordinator matchFlow = matchObject.AddComponent<MatchFlowCoordinator>();
            SetObject(matchFlow, "bowlingLauncher", launcher);
            SetObject(matchFlow, "battingContact", battingContact);
            SetObject(matchFlow, "inputRouter", inputRouter);
            SetObject(matchFlow, "ballTarget", ball.transform);
            Object[] fieldingControllerObjects = new Object[fieldingControllers.Length];
            for (int i = 0; i < fieldingControllers.Length; i++)
                fieldingControllerObjects[i] = fieldingControllers[i];
            SetArray(matchFlow, "fielders", fieldingControllerObjects);

            M33FieldingRestrictionReleaseObserver fieldingReleaseObserver =
                systems.gameObject.AddComponent<M33FieldingRestrictionReleaseObserver>();
            SetObject(fieldingReleaseObserver, "matchFlow", matchFlow);
            SetObject(fieldingReleaseObserver, "fieldingSensor", fieldingRestrictionSensor);
            SetObject(fieldingReleaseObserver, "phaseRules", fieldingPhaseRules);

            M33FieldingPhaseScheduleController phaseScheduleController =
                systems.gameObject.AddComponent<M33FieldingPhaseScheduleController>();
            SetObject(phaseScheduleController, "matchFlow", matchFlow);
            SetObject(phaseScheduleController, "phaseRules", fieldingPhaseRules);

            GameObject touchHudObject = new GameObject("M33_TouchHUD");
            touchHudObject.transform.SetParent(systems.transform, false);
            M33UmpireAdjudicationController umpireController =
                touchHudObject.AddComponent<M33UmpireAdjudicationController>();
            SetObject(umpireController, "matchFlow", matchFlow);
            SetObject(umpireController, "evidenceAdapter", adapter);

            M33MatchTouchHud touchHud = touchHudObject.AddComponent<M33MatchTouchHud>();
            SetObject(touchHud, "matchFlow", matchFlow);
            SetObject(touchHud, "inputRouter", inputRouter);
            SetObject(touchHud, "battingPanel", battingPanel);
            SetObject(touchHud, "bowlingPanel", bowlingPanel);
            SetObject(touchHud, "umpireController", umpireController);

            SetObject(adapter, "matchFlow", matchFlow);

            GameObject unifiedObject = new GameObject("UnifiedMatchSceneEvidenceController");
            unifiedObject.transform.SetParent(systems.transform, false);
            UnifiedMatchSceneEvidenceController unified =
                unifiedObject.AddComponent<UnifiedMatchSceneEvidenceController>();
            SetObject(unified, "matchFlow", matchFlow);
            SetObject(unified, "evidenceAdapter", adapter);
            SetArray(unified, "creaseSensors", new Object[] { strikerCrease, nonStrikerCrease });
            SetArray(unified, "wicketSensors", new Object[] { strikerWicketSensor, nonStrikerWicketSensor });
            Object[] allAnimationRelays = new Object[2 + fielderRelays.Length];
            allAnimationRelays[0] = strikerRelay;
            allAnimationRelays[1] = nonStrikerRelay;
            for (int i = 0; i < fielderRelays.Length; i++)
                allAnimationRelays[i + 2] = fielderRelays[i];
            SetArray(unified, "animationRelays", allAnimationRelays);

            root.SetActive(true);
            inputRouter.SetBattingTurn(false);
            PositionDefaultCamera();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = root;
            Debug.Log("M33 graybox Match scene created at " + ScenePath +
                ". This is a wiring scaffold; boundary coverage, player rigs, UI, animations and physical tuning remain unfinished.");
        }

        private static GameObject CreateBatter(string label, string id, Transform parent, Vector3 position, int groundLayer)
        {
            GameObject root = new GameObject(label);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.constraints = RigidbodyConstraints.FreezeAll;
            body.mass = 75f;
            BatterGroundContactSensor ground = root.AddComponent<BatterGroundContactSensor>();
            SetLayerMask(ground, "groundLayers", 1 << groundLayer);
            GameObject foot = CreatePrimitive(label + "_GroundingFoot", PrimitiveType.Cube, root.transform,
                new Vector3(0f, 0.08f, 0f), new Vector3(0.28f, 0.16f, 0.42f), DefaultLayer);
            BatterGroundingIdentity identity = root.AddComponent<BatterGroundingIdentity>();
            SetPrivateString(identity, "batterId", id);
            SetObject(identity, "groundContact", ground);
            SetArray(identity, "groundingParts", new Object[] { foot.GetComponent<Collider>() });
            return root;
        }

        private static BattingContactController CreateBat(Transform parent, MatchInputRouter inputRouter)
        {
            GameObject bat = CreatePrimitive("Bat_ContactProxy", PrimitiveType.Cube, parent,
                new Vector3(0.45f, 0.9f, 8.0f), new Vector3(0.12f, 0.8f, 0.08f), DefaultLayer);
            BattingContactController contact = bat.AddComponent<BattingContactController>();
            SetObject(contact, "inputRouter", inputRouter);
            return contact;
        }

        private static BatterCreaseGroundingSensor CreateCreaseSensor(string name, Transform parent,
            Vector3 position, BattingEnd end, FieldingEvidenceSceneAdapter adapter)
        {
            GameObject host = new GameObject(name);
            host.transform.SetParent(parent, false);
            host.transform.position = position;
            BoxCollider approach = host.AddComponent<BoxCollider>();
            approach.isTrigger = true;
            approach.size = new Vector3(2.2f, 1.5f, 1.8f);
            GameObject safe = new GameObject("SafeCreaseZone");
            safe.transform.SetParent(host.transform, false);
            safe.transform.localPosition = new Vector3(0f, -0.42f, end == BattingEnd.Striker ? -0.6f : 0.6f);
            BoxCollider safeCollider = safe.AddComponent<BoxCollider>();
            safeCollider.isTrigger = true;
            safeCollider.size = new Vector3(1.8f, 0.12f, 0.45f);
            BatterCreaseGroundingSensor sensor = host.AddComponent<BatterCreaseGroundingSensor>();
            SetObject(sensor, "evidenceAdapter", adapter);
            SetObject(sensor, "safeCreaseZone", safeCollider);
            SetEnum(sensor, "end", (int)end);
            return sensor;
        }

        private static void AddBoundaryTrigger(Transform parent, string name, Vector3 position, Vector3 size)
        {
            GameObject trigger = new GameObject(name);
            trigger.transform.SetParent(parent, false);
            trigger.transform.localPosition = position;
            BoxCollider collider = trigger.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = size;
        }

        private static Transform CreateWicket(string name, Transform parent, Vector3 position)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            GameObject stumps = new GameObject("Stumps");
            stumps.transform.SetParent(root.transform, false);
            for (int i = 0; i < 3; i++)
            {
                GameObject stump = CreatePrimitive("Stump_" + (i + 1), PrimitiveType.Cylinder, stumps.transform,
                    new Vector3((i - 1) * 0.11f, 0.36f, 0f), new Vector3(0.035f, 0.36f, 0.035f), DefaultLayer);
            }
            Transform bailA = CreatePrimitive("Bail_A", PrimitiveType.Cube, root.transform,
                new Vector3(-0.055f, 0.75f, 0f), new Vector3(0.13f, 0.025f, 0.035f), DefaultLayer).transform;
            Transform bailB = CreatePrimitive("Bail_B", PrimitiveType.Cube, root.transform,
                new Vector3(0.055f, 0.75f, 0f), new Vector3(0.13f, 0.025f, 0.035f), DefaultLayer).transform;
            Rigidbody a = bailA.gameObject.AddComponent<Rigidbody>();
            Rigidbody b = bailB.gameObject.AddComponent<Rigidbody>();
            a.mass = 0.02f; b.mass = 0.02f;
            return root.transform;
        }

        private static FieldingEvidenceAnimationRelay AddRelay(GameObject host,
            FieldingEvidenceSceneAdapter adapter, Transform ball, string batterId)
        {
            FieldingEvidenceAnimationRelay relay = host.AddComponent<FieldingEvidenceAnimationRelay>();
            SetObject(relay, "evidenceAdapter", adapter);
            SetObject(relay, "ballTransform", ball);
            if (!string.IsNullOrEmpty(batterId)) SetPrivateString(relay, "batterId", batterId);
            return relay;
        }

        private static GameObject CreatePrimitive(string name, PrimitiveType type, Transform parent,
            Vector3 position, Vector3 scale, int layer)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.layer = layer;
            return go;
        }

        private static GameObject Child(GameObject parent, string name)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        private static Transform Marker(string name, Transform parent, Vector3 position)
        {
            GameObject marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.position = position;
            return marker.transform;
        }

        private static void PositionDefaultCamera()
        {
            Camera camera = Camera.main;
            if (camera == null) return;
            camera.transform.position = new Vector3(0f, 24f, -29f);
            camera.transform.rotation = Quaternion.Euler(34f, 0f, 0f);
            camera.fieldOfView = 55f;
        }

        private static int EnsureGroundLayer()
        {
            int existing = LayerMask.NameToLayer("Ground");
            if (existing >= 0) return existing;

            Object[] settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (settings == null || settings.Length == 0)
            {
                Debug.LogError("Could not load ProjectSettings/TagManager.asset.");
                return -1;
            }

            SerializedObject tagManager = new SerializedObject(settings[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null) return -1;

            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = "Ground";
                    tagManager.ApplyModifiedProperties();
                    return i;
                }
            }

            Debug.LogError("No free user layer is available for the Ground layer.");
            return -1;
        }

        private static void SetObject(Object target, string property, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null) { Debug.LogWarning("M33 builder could not find serialized field: " + property); return; }
            field.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string property, Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null || !field.isArray)
            {
                Debug.LogWarning("M33 builder could not find serialized array: " + property);
                return;
            }
            field.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                field.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnum(Object target, string property, int index)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null) { Debug.LogWarning("M33 builder could not find enum field: " + property); return; }
            field.enumValueIndex = index;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayerMask(Object target, string property, int mask)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null) { Debug.LogWarning("M33 builder could not find layer mask: " + property); return; }
            field.intValue = mask;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetPrivateString(Object target, string property, string value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty field = serialized.FindProperty(property);
            if (field == null) { Debug.LogWarning("M33 builder could not find string field: " + property); return; }
            field.stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif