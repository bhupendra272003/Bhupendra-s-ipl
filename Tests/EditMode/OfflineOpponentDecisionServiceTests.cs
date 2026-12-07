using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class OfflineOpponentDecisionServiceTests
    {
        [Test]
        public void BattingAdapterCreatesCommandFromRecommendation()
        {
            Assert.IsTrue(OfflineOpponentDecisionService.TryCreateBattingCommand(
                12f, 7, 4f, 0.9f, 0.9f, 0.8f,
                ShotDirection.Cover, 10f, out var command, out var recommendation));

            Assert.IsNotNull(command);
            Assert.AreEqual(recommendation.ShotType, command.ShotType);
            Assert.AreEqual(ShotDirection.Cover, command.Direction);
            Assert.AreEqual(10f, command.InputTime);
        }

        [Test]
        public void BowlingAdapterMapsSpinYorkerAndLineIntoLaunchCommand()
        {
            Assert.IsTrue(OfflineOpponentDecisionService.TryCreateBowlingCommand(
                0.5f, 0.3f, 0.9f, 0.2f, 0.9f,
                13f, 10, 2, 1, 4, 20f,
                out var command, out var recommendation));

            Assert.IsNotNull(command);
            Assert.AreEqual(BowlingDeliveryType.LegSpin, command.DeliveryType);
            Assert.AreEqual(recommendation.Power01, command.Power01);
            Assert.AreEqual(20f, command.ReleaseTime);
            Assert.That(command.Length01, Is.InRange(0f, 1f));
            Assert.That(command.Line01, Is.InRange(-1f, 1f));
        }

        [Test]
        public void RejectsExhaustedBowlerQuotaWithoutCommand()
        {
            Assert.IsFalse(OfflineOpponentDecisionService.TryCreateBowlingCommand(
                0.5f, 0.5f, 0.5f, 0.5f, 0.5f,
                8f, 30, 6, 4, 4, 20f, out var command, out _));
            Assert.IsNull(command);
        }

        [Test]
        public void RejectsInvalidTimestampAndDirection()
        {
            Assert.IsFalse(OfflineOpponentDecisionService.TryCreateBattingCommand(
                8f, 8, 10f, 0.5f, 0.5f, 0.5f,
                ShotDirection.Straight, float.NaN, out var command, out _));
            Assert.IsNull(command);

            Assert.IsFalse(OfflineOpponentDecisionService.TryCreateBattingCommand(
                8f, 8, 10f, 0.5f, 0.5f, 0.5f,
                (ShotDirection)999, 1f, out command, out _));
            Assert.IsNull(command);
        }
    }
}