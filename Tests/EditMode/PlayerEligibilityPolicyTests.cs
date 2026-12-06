using NUnit.Framework;
using IPLLegends.Players;
public class PlayerEligibilityPolicyTests
{
    [TestCase("PAK")] [TestCase("pak")] [TestCase("BAN")]
    public void CustomBlockedCountriesAreIneligible(string code) { Assert.IsTrue(PlayerEligibilityPolicy.IsBlocked(code)); Assert.IsFalse(PlayerEligibilityPolicy.IsEligible(code)); }
    [TestCase("IRL")] [TestCase("SCO")] [TestCase("NEP")] [TestCase("NED")] [TestCase("NAM")] [TestCase("OMA")] [TestCase("UAE")] [TestCase("USA")] [TestCase("CAN")] [TestCase("ZWE")] [TestCase("UGA")] [TestCase("PNG")]
    public void AssociateCountriesAreSupported(string code) { Assert.IsTrue(PlayerEligibilityPolicy.IsAssociateCountry(code)); Assert.IsTrue(PlayerEligibilityPolicy.IsEligible(code)); }
    [Test] public void NonIndianPlayersCountAsOverseas() => Assert.IsTrue(PlayerEligibilityPolicy.CountsAsOverseas("IRL"));
}
