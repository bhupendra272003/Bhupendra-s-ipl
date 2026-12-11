#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using IPLLegends.Presentation;

namespace IPLLegends.EditorTools
{
    /// <summary>Adds the M125 procedural venue shell to the registered match scene.</summary>
    public static class M125StadiumPresentationBuilder
    {
        private const string ScenePath = "Assets/Scenes/IPLLegends_Match_Blockout.unity";

        [MenuItem("IPLLegends/M125/Build Stadium Presentation")]
        public static void Build()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new System.InvalidOperationException("Registered match scene is missing: " + ScenePath);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Transform environment = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
                foreach (Transform candidate in transforms)
                    if (candidate.name == "Environment") { environment = candidate; break; }
                if (environment != null) break;
            }

            if (environment == null)
                throw new System.InvalidOperationException("Match scene does not contain the Environment root.");

            StadiumPresentationController controller =
                environment.GetComponent<StadiumPresentationController>();
            if (controller == null) controller = environment.gameObject.AddComponent<StadiumPresentationController>();
            if (!controller.Configure("sawai-mansingh"))
                throw new System.InvalidOperationException("Could not build the default Jaipur home venue.");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("M125 stadium presentation generated for Sawai Mansingh Stadium. Venue changes can be made through StadiumPresentationController.Configure(stadiumId).");
        }
    }
}
#endif