using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

public class BattingTimingTests
{
    [Test]
    public void IdealInputLeadProducesPerfectQuality()
    {
        Assert.AreEqual(1f, ShotTimingEvaluator.EvaluateQuality(0.14f, 0.14f, 0.22f), 0.0001f);
        Assert.AreEqual(ShotTimingGrade.Perfect, ShotTimingEvaluator.GetGrade(0.14f, 0.14f, 0.22f));
    }

    [Test]
    public void TimingOutsideToleranceHasZeroQuality()
    {
        Assert.AreEqual(0f, ShotTimingEvaluator.EvaluateQuality(0.5f, 0.14f, 0.22f), 0.0001f);
    }

    [Test]
    public void EarlyAndLateInputsAreDistinguished()
    {
        Assert.AreEqual(ShotTimingGrade.Early, ShotTimingEvaluator.GetGrade(0.01f, 0.14f, 0.22f));
        Assert.AreEqual(ShotTimingGrade.Late, ShotTimingEvaluator.GetGrade(0.5f, 0.14f, 0.22f));
    }

    [Test]
    public void ZeroToleranceIsSafelyClamped()
    {
        Assert.DoesNotThrow(() => ShotTimingEvaluator.EvaluateQuality(0.14f, 0.14f, 0f));
    }
}
