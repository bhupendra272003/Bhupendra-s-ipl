using UnityEngine;
using IPLLegends.Persistence;
using IPLLegends.Presentation;

namespace IPLLegends.Persistence
{
    /// <summary>Owns the delivery/result autosave bridge for the human career in an offline match.</summary>
    public sealed class CareerMatchAutosaveController : MonoBehaviour
    {
        private MatchDeliveryCareerAutosaveBridge bridge;

        public bool IsConfigured => bridge != null;
        public bool LastSaveSucceeded => bridge != null && bridge.LastSaveSucceeded;
        public string LastSaveError => bridge != null ? bridge.LastSaveError : "Autosave is not configured.";

        public bool Configure(MatchFlowCoordinator coordinator, CareerSave humanCareer)
        {
            if (coordinator == null || coordinator.Session == null || humanCareer == null ||
                string.IsNullOrWhiteSpace(humanCareer.careerId))
                return false;

            if (bridge != null) bridge.Dispose();
            bridge = new MatchDeliveryCareerAutosaveBridge(new CareerSaveService(), humanCareer, coordinator.Session);
            bridge.SaveFailed += HandleSaveFailed;
            return bridge.TrySaveNow();
        }

        private void OnDestroy()
        {
            if (bridge == null) return;
            bridge.SaveFailed -= HandleSaveFailed;
            bridge.Dispose();
            bridge = null;
        }

        private void HandleSaveFailed(System.Exception exception)
        {
            Debug.LogError("IPL LEGENDS career autosave failed: " + exception.Message);
        }
    }
}
