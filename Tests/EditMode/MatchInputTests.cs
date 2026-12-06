using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

public class MatchInputTests
{
    [TestCase(100f, 0f, ShotDirection.Point)]
    [TestCase(100f, 100f, ShotDirection.Cover)]
    [TestCase(0f, 100f, ShotDirection.Straight)]
    [TestCase(-100f, 100f, ShotDirection.MidOn)]
    [TestCase(-100f, 0f, ShotDirection.MidWicket)]
    [TestCase(-100f, -100f, ShotDirection.SquareLeg)]
    [TestCase(0f, -100f, ShotDirection.FineLeg)]
    [TestCase(100f, -100f, ShotDirection.ThirdMan)]
    public void SwipeMapsToExpectedShotDirection(float x, float y, ShotDirection expected)
    {
        Assert.AreEqual(expected, ShotDirectionClassifier.Classify(new Vector2(x, y)));
    }

    [Test]
    public void TinySwipeDefaultsToStraight()
    {
        Assert.AreEqual(ShotDirection.Straight, ShotDirectionClassifier.Classify(new Vector2(3f, 4f), 35f));
    }

    [Test]
    public void BowlingCommandClampsInputs()
    {
        var command = new BowlingDeliveryCommand(BowlingDeliveryType.Fast, 2f, -1f, 1.5f, 3f);
        Assert.AreEqual(1f, command.Line01);
        Assert.AreEqual(0f, command.Length01);
        Assert.AreEqual(1f, command.Power01);
    }
}
