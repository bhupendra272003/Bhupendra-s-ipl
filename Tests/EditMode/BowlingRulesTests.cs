using NUnit.Framework;
using IPLLegends.Rules;
public class BowlingRulesTests
{
    [TestCase(5,1)] [TestCase(10,2)] [TestCase(20,4)]
    public void ReturnsConfiguredQuota(int overs,int expected) => Assert.AreEqual(expected,BowlingRules.GetMaxOversPerBowler(overs));
    [TestCase(5,0,true)] [TestCase(5,1,false)] [TestCase(10,1,true)] [TestCase(10,2,false)] [TestCase(20,3,true)] [TestCase(20,4,false)]
    public void EnforcesQuota(int format,int completed,bool expected) => Assert.AreEqual(expected,BowlingRules.CanStartOver(format,completed));
    [Test] public void UnsupportedFormatThrows() => Assert.Throws<System.ArgumentOutOfRangeException>(()=>BowlingRules.GetMaxOversPerBowler(15));
}
