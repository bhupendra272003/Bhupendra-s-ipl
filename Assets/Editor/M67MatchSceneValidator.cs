#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using IPLLegends.Presentation;

namespace IPLLegends.EditorTools
{
    /// <summary>
    /// Validates the generated match-scene wiring without silently repairing or mutating it.
    /// </summary>
    public static class M67MatchSceneValidator
    {
        private const string ScenePath = "Assets/Scenes/IPLLegends_Match_Blockout.unity";

        [MenuItem("IPLLegends/M67/Build And Validate Match Scene")]
        public static void BuildAndValidate()
        {
            M33MatchSceneBuilder.BuildMatchScene();
            Scene active = SceneManager.GetActiveScene();
            if (active.path != ScenePath)
            {
                Debug.LogWarning("M67 validation skipped: the registered match scene was not opened by the builder.");
                return;
            }
            ValidateScene(active);
        }

        [MenuItem("IPLLegends/M67/Validate Registered Match Scene")]
        public static void ValidateRegisteredScene()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                Debug.LogError("M67 validation failed: registered match scene is missing at " + ScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try { ValidateScene(scene); }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        /// <summary>Build-gate entry point: validates the generated scene without opening UI dialogs.</summary>
        public static bool ValidateRegisteredSceneForBuild()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
            {
                Debug.LogError("M67 validation failed: registered match scene is missing at " + ScenePath);
                return false;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try { return ValidateScene(scene); }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        private static bool ValidateScene(Scene scene)
        {
            var errors = new List<string>();
            var warnings = new List<string>();

            Require<MatchFlowCoordinator>(scene, errors);
            Require<ImpactPlayerSelectionPanel>(scene, errors);
            Require<ImpactPlayerMatchBridge>(scene, errors);
            Require<MatchCommentaryPresenter>(scene, errors);
            Require<CommentarySpeechController>(scene, errors);
            Require<IPLLegends.Persistence.CareerMatchAutosaveController>(scene, errors);
            Require<OfflineFielderActionDirector>(scene, errors);
            Require<OfflineCpuOpponentTurnDirector>(scene, errors);
            Require<MatchBootstrapSceneBridge>(scene, errors);
            Require<MatchRosterIdentityBinder>(scene, errors);
            Require<MatchLifecycleScreenPresenter>(scene, errors);
            Require<UnifiedMatchSceneEvidenceController>(scene, errors);
            Require<M33UmpireAdjudicationController>(scene, errors);
            Require<M33MatchTouchHud>(scene, errors);
            Require<ReviewedDecisionScoringBridge>(scene, errors);
            Require<DecisionReviewMatchController>(scene, errors);
            Require<FieldingEvidenceSceneAdapter>(scene, errors);
            Require<LbwReviewEvidenceSceneSensor>(scene, errors);
            Require<CricketBallPhysics>(scene, errors);
            Require<BattingContactController>(scene, errors);
            Require<BowlingDeliveryLaunchController>(scene, errors);
            Require<Canvas>(scene, errors);
            Require<EventSystem>(scene, errors);
            Require<Camera>(scene, errors);

            FielderChaseController[] fielders = FindAll<FielderChaseController>(scene);
            if (fielders.Length != 11)
                errors.Add("Expected exactly 11 generated fielder controllers; found " + fielders.Length + ".");
            int controlledFielders = FindAll<FielderBallControlController>(scene).Length;
            if (controlledFielders != 11)
                errors.Add("Expected exactly 11 controlled fielding components; found " + controlledFielders + ".");

            WicketBreakStateSensor[] wickets = FindAll<WicketBreakStateSensor>(scene);
            if (wickets.Length != 2)
                errors.Add("Expected two wicket-break sensors; found " + wickets.Length + ".");

            LbwReviewEvidenceSceneSensor lbwSensor =
                FindAll<LbwReviewEvidenceSceneSensor>(scene).FirstOrDefault();
            if (lbwSensor != null)
            {
                RequireReference(lbwSensor, "matchFlow", errors);
                RequireReference(lbwSensor, "evidenceAdapter", errors);
                RequireReference(lbwSensor, "legalitySensor", errors);
                RequireReference(lbwSensor, "inputRouter", errors);
                RequireReference(lbwSensor, "strikerWicket", errors);
                RequireReference(lbwSensor, "pitchSurfaceCollider", errors);
                RequireReference(lbwSensor, "batCollider", errors);
                RequireReference(lbwSensor, "strikerPadCollider", errors);
                SerializedObject lbwSerialized = new SerializedObject(lbwSensor);
                SerializedProperty groundLayers = lbwSerialized.FindProperty("groundLayers");
                if (groundLayers == null || groundLayers.intValue == 0)
                    errors.Add("LBW review sensor groundLayers must include the pitch ground layer.");
            }

            ReviewedDecisionScoringBridge reviewScoring =
                FindAll<ReviewedDecisionScoringBridge>(scene).FirstOrDefault();
            if (reviewScoring != null)
            {
                RequireReference(reviewScoring, "matchFlow", errors);
                RequireReference(reviewScoring, "evidenceAdapter", errors);
            }

            DecisionReviewMatchController reviewController =
                FindAll<DecisionReviewMatchController>(scene).FirstOrDefault();
            if (reviewController != null)
            {
                RequireReference(reviewController, "matchFlow", errors);
                RequireReference(reviewController, "evidenceAdapter", errors);
                RequireReference(reviewController, "lbwEvidenceSensor", errors);
                RequireReference(reviewController, "umpireController", errors);
                RequireReference(reviewController, "scoringBridge", errors);
            }

            M33MatchTouchHud matchHud = FindAll<M33MatchTouchHud>(scene).FirstOrDefault();
            if (matchHud != null)
                RequireReference(matchHud, "reviewController", errors);

            ImpactPlayerSelectionPanel impactPanel =
                FindAll<ImpactPlayerSelectionPanel>(scene).FirstOrDefault();
            if (impactPanel != null)
            {
                RequireReference(impactPanel, "incomingPlayerDropdown", errors);
                RequireReference(impactPanel, "replacedPlayerDropdown", errors);
                RequireReference(impactPanel, "applyButton", errors);
                RequireReference(impactPanel, "eligibilityText", errors);
                RequireReference(impactPanel, "statusText", errors);
            }

            ImpactPlayerMatchBridge impactBridge =
                FindAll<ImpactPlayerMatchBridge>(scene).FirstOrDefault();
            if (impactBridge != null)
            {
                RequireReference(impactBridge, "selectionPanel", errors);
                RequireReference(impactBridge, "matchFlowCoordinator", errors);
            }

            MatchFlowCoordinator flow = FindAll<MatchFlowCoordinator>(scene).FirstOrDefault();
            if (flow != null)
            {
                RequireReference(flow, "bowlingLauncher", errors);
                RequireReference(flow, "fieldingEvidenceAdapter", errors);
                RequireReference(flow, "battingContact", errors);
                RequireReference(flow, "inputRouter", errors);
                RequireReference(flow, "ballTarget", errors);
                RequireReference(flow, "fieldingPositioning", errors);
                RequireReference(flow, "commentaryPresenter", errors);
                SerializedObject serialized = new SerializedObject(flow);
                SerializedProperty array = serialized.FindProperty("fielders");
                if (array == null || !array.isArray || array.arraySize != 11)
                    errors.Add("MatchFlowCoordinator.fielders must contain exactly 11 entries.");
                else
                    for (int i = 0; i < array.arraySize; i++)
                        if (array.GetArrayElementAtIndex(i).objectReferenceValue == null)
                            errors.Add("MatchFlowCoordinator.fielders contains a missing reference at index " + i + ".");
            }

            OfflineCpuOpponentTurnDirector cpuDirector =
                FindAll<OfflineCpuOpponentTurnDirector>(scene).FirstOrDefault();
            if (cpuDirector != null)
            {
                RequireReference(cpuDirector, "coordinator", errors);
                RequireReference(cpuDirector, "inputRouter", errors);
                RequireReference(cpuDirector, "bowlingLauncher", errors);
                RequireReference(cpuDirector, "batterContactPoint", errors);
                RequireReference(cpuDirector, "battingContact", errors);
                RequireReference(cpuDirector, "evidenceAdapter", errors);
                SerializedObject cpuSerialized = new SerializedObject(cpuDirector);
                SerializedProperty cpuFielders = cpuSerialized.FindProperty("fielders");
                if (cpuFielders == null || !cpuFielders.isArray || cpuFielders.arraySize != 11)
                    errors.Add("OfflineCpuOpponentTurnDirector.fielders must contain exactly 11 entries.");
                else
                    for (int i = 0; i < cpuFielders.arraySize; i++)
                        if (cpuFielders.GetArrayElementAtIndex(i).objectReferenceValue == null)
                            errors.Add("OfflineCpuOpponentTurnDirector.fielders contains a missing reference at index " + i + ".");
            }

            OfflineFielderActionDirector fielderDirector =
                FindAll<OfflineFielderActionDirector>(scene).FirstOrDefault();
            if (fielderDirector != null)
            {
                RequireReference(fielderDirector, "evidenceAdapter", errors);
                RequireReference(fielderDirector, "strikerWicket", errors);
                RequireReference(fielderDirector, "nonStrikerWicket", errors);
                RequireReference(fielderDirector, "returnTarget", errors);
                SerializedObject fieldingSerialized = new SerializedObject(fielderDirector);
                SerializedProperty controls = fieldingSerialized.FindProperty("fielders");
                if (controls == null || !controls.isArray || controls.arraySize != 11)
                    errors.Add("OfflineFielderActionDirector.fielders must contain exactly 11 entries.");
                else
                    for (int i = 0; i < controls.arraySize; i++)
                        if (controls.GetArrayElementAtIndex(i).objectReferenceValue == null)
                            errors.Add("OfflineFielderActionDirector.fielders contains a missing reference at index " + i + ".");
            }

            BatterRunningMotionController[] runners = FindAll<BatterRunningMotionController>(scene);
            if (runners.Length != 2)
                errors.Add("Expected two BatterRunningMotionController components for the two batter proxies.");
            foreach (BatterRunningMotionController runner in runners)
            {
                RequireReference(runner, "evidenceAdapter", errors);
                RequireReference(runner, "strikerSafeZone", errors);
                RequireReference(runner, "nonStrikerSafeZone", errors);
            }

            BowlingDeliveryLaunchController launcher =
                FindAll<BowlingDeliveryLaunchController>(scene).FirstOrDefault();
            if (launcher != null)
            {
                RequireReference(launcher, "ball", errors);
                RequireReference(launcher, "releasePoint", errors);
                RequireReference(launcher, "yorkerEnd", errors);
                RequireReference(launcher, "shortEnd", errors);
                RequireReference(launcher, "pitchRightReference", errors);
            }

            if (!EditorBuildSettings.scenes.Any(x => x.enabled && x.path == ScenePath))
                errors.Add("Registered match scene is not enabled in Build Settings.");

            if (errors.Count == 0)
                Debug.Log("M67 MATCH SCENE VALIDATION PASSED — required components and serialized references are present. This does not replace Play Mode or Android testing.", scene.GetRootGameObjects().FirstOrDefault());
            else
                Debug.LogError("M67 MATCH SCENE VALIDATION FAILED (" + errors.Count + " errors):\n- " + string.Join("\n- ", errors));

            foreach (string warning in warnings) Debug.LogWarning(warning);
            return errors.Count == 0;
        }

        private static void Require<T>(Scene scene, List<string> errors) where T : Component
        {
            if (FindAll<T>(scene).Length == 0)
                errors.Add("Missing required scene component: " + typeof(T).Name + ".");
        }

        private static T[] FindAll<T>(Scene scene) where T : Component
        {
            var found = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
                found.AddRange(root.GetComponentsInChildren<T>(true));
            return found.ToArray();
        }

        private static void RequireReference(Component component, string propertyName, List<string> errors)
        {
            SerializedObject serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.propertyType != SerializedPropertyType.ObjectReference ||
                property.objectReferenceValue == null)
                errors.Add(typeof(Component).Name + "." + component.GetType().Name +
                    " has a missing serialized reference: " + propertyName + ".");
        }
    }
}
#endif