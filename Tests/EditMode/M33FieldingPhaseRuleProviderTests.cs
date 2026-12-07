using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class M33FieldingPhaseRuleProviderTests
    {
        [Test]
        public void PhaseRuleIsUnavailableUntilExplicitlyConfigured()
        {
            GameObject host = new GameObject("FieldingPhaseRules");
            try
            {
                M33FieldingPhaseRuleProvider provider = host.AddComponent<M33FieldingPhaseRuleProvider>();
                string phase;
                int allowance;
                Assert.IsFalse(provider.TryGetActiveRule(out phase, out allowance));
                Assert.IsNull(phase);
                Assert.AreEqual(-1, allowance);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void ExplicitPhaseRuleIsReturnedWithoutHardcodedCompetitionAssumptions()
        {
            GameObject host = new GameObject("FieldingPhaseRules");
            try
            {
                M33FieldingPhaseRuleProvider provider = host.AddComponent<M33FieldingPhaseRuleProvider>();
                Assert.IsTrue(provider.SetActivePhase("custom_powerplay", 3));
                string phase;
                int allowance;
                Assert.IsTrue(provider.TryGetActiveRule(out phase, out allowance));
                Assert.AreEqual("custom_powerplay", phase);
                Assert.AreEqual(3, allowance);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test]
        public void InvalidPhaseRuleIsRejectedAndClearRemovesPreviousRule()
        {
            GameObject host = new GameObject("FieldingPhaseRules");
            try
            {
                M33FieldingPhaseRuleProvider provider = host.AddComponent<M33FieldingPhaseRuleProvider>();
                Assert.IsFalse(provider.SetActivePhase(" ", 2));
                Assert.IsFalse(provider.SetActivePhase("death", -1));
                Assert.IsTrue(provider.SetActivePhase("death", 5));
                provider.ClearActivePhase();
                Assert.IsFalse(provider.HasActiveRule);
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
