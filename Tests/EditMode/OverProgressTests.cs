using NUnit.Framework;
using IPLLegends.Rules;
public class OverProgressTests
{
    [Test] public void SixLegalBallsCompleteOneOver()
    {
        var p=new OverProgress(); for(int i=0;i<5;i++) Assert.IsFalse(p.RegisterDelivery(false,false));
        Assert.IsTrue(p.RegisterDelivery(false,false)); Assert.AreEqual(1,p.completedOvers); Assert.AreEqual(0,p.legalBallsInCurrentOver);
    }
    [Test] public void WidesAndNoBallsDoNotCountAsLegalBalls()
    {
        var p=new OverProgress(); p.RegisterDelivery(true,false); p.RegisterDelivery(false,true);
        for(int i=0;i<5;i++) p.RegisterDelivery(false,false);
        Assert.AreEqual(0,p.completedOvers); Assert.AreEqual(5,p.legalBallsInCurrentOver);
        Assert.IsTrue(p.RegisterDelivery(false,false)); Assert.AreEqual(1,p.completedOvers);
    }
}
