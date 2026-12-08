using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class UnifiedMatchSceneEvidenceControllerPlayModeTests
    {
        [Test]
        public void MissingSceneReferencesProduceActionableValidationErrors()
        {
            GameObject host = new GameObject("M33_UnifiedEvidenceController");
            try
            {
                UnifiedMatchSceneEvidenceController controller =
                    host.AddComponent<UnifiedMatchSceneEvidenceController>();
                Assert.IsFalse(controller.ValidateConfiguration());
                Assert.IsFalse(controller.IsConfigurationValid);
                Assert.IsNotEmpty(controller.ValidationErrors);
                StringAssert.Contains("MatchFlowCoordinator", string.Join(" ", controller.ValidationErrors));
                StringAssert.Contains("FieldingEvidenceSceneAdapter", string.Join(" ", controller.ValidationErrors));
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void ControllerDoesNotSignalReadyWhenMatchFlowIsNotAssigned()
        {
            GameObject host = new GameObject("M33_UnifiedEvidenceController");
            try
            {
                UnifiedMatchSceneEvidenceController controller =
                    host.AddComponent<UnifiedMatchSceneEvidenceController>();
                int readyCount = 0;
                controller.DeliveryReadyForUmpireInput += () => readyCount++;
                Assert.IsFalse(controller.ValidateConfiguration());
                Assert.AreEqual(0, readyCount);
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}