using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

public class M33MatchInputRouterTests
{
    private GameObject routerObject;
    private GameObject battingObject;
    private GameObject bowlingObject;
    private MatchInputRouter router;
    private BattingControlPanel batting;
    private BowlingControlPanel bowling;

    [SetUp]
    public void SetUp()
    {
        routerObject = new GameObject("Router");
        battingObject = new GameObject("BattingPanel");
        bowlingObject = new GameObject("BowlingPanel");
        router = routerObject.AddComponent<MatchInputRouter>();
        batting = battingObject.AddComponent<BattingControlPanel>();
        bowling = bowlingObject.AddComponent<BowlingControlPanel>();

        SetReference(router, "battingPanel", batting);
        SetReference(router, "bowlingPanel", bowling);
        router.enabled = false;
        router.enabled = true;
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(routerObject);
        Object.DestroyImmediate(battingObject);
        Object.DestroyImmediate(bowlingObject);
    }

    [Test]
    public void ShotCommandIsForwardedThroughRouter()
    {
        BattingShotCommand received = null;
        router.ShotRequested += command => received = command;

        batting.SelectLoft();
        batting.SetDirection(ShotDirection.Cover);
        batting.ConfirmShot();

        Assert.IsNotNull(received);
        Assert.AreEqual(BattingShotType.Loft, received.ShotType);
        Assert.AreEqual(ShotDirection.Cover, received.Direction);
    }

    [Test]
    public void RunningIntentIsForwardedThroughRouter()
    {
        bool? received = null;
        router.RunIntentChanged += running => received = running;

        batting.StartRun();
        Assert.AreEqual(true, received);
        batting.CancelRun();
        Assert.AreEqual(false, received);
    }

    [Test]
    public void BowlingDeliveryCommandIsForwardedThroughRouter()
    {
        BowlingDeliveryCommand received = null;
        router.DeliveryRequested += command => received = command;

        bowling.SelectLegSpin();
        bowling.SetTarget(-0.4f, 0.8f);
        bowling.SetPower(0.9f);
        bowling.ReleaseDelivery();

        Assert.IsNotNull(received);
        Assert.AreEqual(BowlingDeliveryType.LegSpin, received.DeliveryType);
        Assert.AreEqual(-0.4f, received.Line01, 0.001f);
        Assert.AreEqual(0.8f, received.Length01, 0.001f);
        Assert.AreEqual(0.9f, received.Power01, 0.001f);
    }

    private static void SetReference<T>(object target, string fieldName, T value) where T : Object
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "Expected serialized field " + fieldName);
        field.SetValue(target, value);
    }
}