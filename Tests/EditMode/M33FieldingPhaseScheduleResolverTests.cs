using NUnit.Framework;
using IPLLegends.Presentation;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class M33FieldingPhaseScheduleResolverTests
    {
        private static IPLSeasonRuleProfile CreateProfile()
        {
            return IPLSeasonRuleProfile.CreateIpl2026();
        }

        [Test]
        public void ResolvesPowerplayAllowanceBeforeConfiguredLegalBallBoundary()
        {
            var profile = CreateProfile();
            string phase;
            int allowance;

            Assert.IsTrue(M33FieldingPhaseScheduleResolver.TryResolve(profile, 20, 35,
                out phase, out allowance));

            Assert.AreEqual("ipl-2026-v1/powerplay", phase);
            Assert.AreEqual(profile.fieldersOutsidePowerplayLimit, allowance);
        }

        [Test]
        public void SwitchesToPostPowerplayAtExactSixOverBoundary()
        {
            var profile = CreateProfile();
            string phase;
            int allowance;

            Assert.IsTrue(M33FieldingPhaseScheduleResolver.TryResolve(profile, 20, 36,
                out phase, out allowance));

            Assert.AreEqual("ipl-2026-v1/after-powerplay", phase);
            Assert.AreEqual(profile.fieldersOutsideAfterPowerplayLimit, allowance);
        }

        [Test]
        public void DoesNotResolveCustomFiveOverFormatUsingTwentyOverIplProfile()
        {
            string phase;
            int allowance;

            Assert.IsFalse(M33FieldingPhaseScheduleResolver.TryResolve(CreateProfile(), 5, 0,
                out phase, out allowance));

            Assert.IsNull(phase);
            Assert.AreEqual(-1, allowance);
        }

        [Test]
        public void RejectsLegalBallCountOutsideInningsRange()
        {
            string phase;
            int allowance;

            Assert.IsFalse(M33FieldingPhaseScheduleResolver.TryResolve(CreateProfile(), 20, 121,
                out phase, out allowance));
        }

        [Test]
        public void RejectsMissingProfileAndNegativeBallCount()
        {
            string phase;
            int allowance;

            Assert.IsFalse(M33FieldingPhaseScheduleResolver.TryResolve(null, 20, 0,
                out phase, out allowance));
            Assert.IsFalse(M33FieldingPhaseScheduleResolver.TryResolve(CreateProfile(), 20, -1,
                out phase, out allowance));
        }

        [Test]
        public void UsesConfiguredProfileValuesInsteadOfHardcodedAllowances()
        {
            var profile = CreateProfile();
            profile.fieldersOutsidePowerplayLimit = 1;
            profile.fieldersOutsideAfterPowerplayLimit = 4;
            string phase;
            int allowance;

            Assert.IsTrue(M33FieldingPhaseScheduleResolver.TryResolve(profile, 20, 0,
                out phase, out allowance));
            Assert.AreEqual(1, allowance);

            Assert.IsTrue(M33FieldingPhaseScheduleResolver.TryResolve(profile, 20, 36,
                out phase, out allowance));
            Assert.AreEqual(4, allowance);
        }
    }
}
