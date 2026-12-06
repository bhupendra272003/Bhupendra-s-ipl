using UnityEngine.SceneManagement;
namespace IPLLegends.Application
{
    public static class SceneNavigator
    {
        public static void Load(string sceneName) { if (!string.IsNullOrWhiteSpace(sceneName)) SceneManager.LoadScene(sceneName); }
    }
}
