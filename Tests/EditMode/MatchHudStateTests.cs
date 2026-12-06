using NUnit.Framework;
using IPLLegends.Presentation;

public class MatchHudStateTests
{
    [Test]
    public void OversTextUsesLegalBallsNotDeliveryCount()
    {
        var state = new MatchHudState { legalBalls = 47, totalOvers = 20 };
        Assert.AreEqual("7.5", state.OversText);
    }

    [Test]
    public void RequiredRunRateUsesRemainingLegalBalls()
    {
        var state = new MatchHudState { runs = 170, target = 180, legalBalls = 114, totalOvers = 20 };
        Assert.AreEqual(10f, state.RequiredRunRate, 0.001f);
        Assert.AreEqual("10.00", state.RequiredRunRateText);
    }

    [Test]
    public void RequiredRunRateIsZeroWhenTargetAlreadyReached()
    {
        var state = new MatchHudState { runs = 180, target = 180, legalBalls = 114, totalOvers = 20 };
        Assert.AreEqual(0f, state.RequiredRunRate);
    }

    [Test]
    public void ScoreTextClampsInvalidDisplayValues()
    {
        var state = new MatchHudState { runs = -4, wickets = 15 };
        Assert.AreEqual("0/10", state.ScoreText);
    }
}
