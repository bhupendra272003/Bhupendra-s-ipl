using UnityEngine;
using IPLLegends.Persistence;
namespace IPLLegends.Application
{
    /// <summary>Attach to a GameObject in Boot. M1 intentionally initializes no network services.</summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }
        public LocalSaveService Saves { get; private set; }
        public LocalProfile CurrentProfile { get; private set; }
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject); Saves = new LocalSaveService(); CurrentProfile = Saves.LoadProfile();
        }
        public void CreateProfile(string displayName) { CurrentProfile = LocalProfile.Create(displayName); Saves.SaveProfile(CurrentProfile); }
        public void SaveCurrentProfile() { if (CurrentProfile != null) Saves.SaveProfile(CurrentProfile); }
    }
}
