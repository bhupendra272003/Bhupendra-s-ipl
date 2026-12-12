using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class FrontEndContinueNavigationTests
    {
        [Test]
        public void ContinueOpensTeamSelectionWhenALocalCareerExists()
        {
            Assert.AreEqual(FrontEndSceneCatalog.TeamSelection,
                FrontEndSceneCatalog.GetContinueCareerTarget(true));
        }

        [Test]
        public void ContinueOpensFranchiseHubWhenNoLocalCareerExists()
        {
            Assert.AreEqual(FrontEndSceneCatalog.FranchiseHub,
                FrontEndSceneCatalog.GetContinueCareerTarget(false));
        }
    }
}
