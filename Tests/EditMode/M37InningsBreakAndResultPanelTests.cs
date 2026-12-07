using IPLLegends.Presentation;
using IPLLegends.Rules;
using NUnit.Framework;

namespace IPLLegends.EditModeTests
{
    public sealed class M37InningsBreakAndResultPanelTests
    {
        [Test]
        public void ResultSummary_PrefersAuthoritativeSessionSummary()
        {
            var result = new MatchResult
            {
                summary = "HOME won by 24 runs.",
                resultType = MatchResultType.FirstBattingTeamWonByRuns,
                winnerTeamId = "HOME"
            };

            Assert.AreEqual("HOME won by 24 runs.",
                M37InningsBreakAndResultPanel.FormatResultSummary(result));
        }

        [Test]
        public void ResultSummary_UsesTieFallbackWhenSummaryMissing()
        {
            var result = new MatchResult { resultType = MatchResultType.Tie };

            Assert.AreEqual("Match tied.",
                M37InningsBreakAndResultPanel.FormatResultSummary(result));
        }

        [Test]
        public void ResultSummary_HandlesMissingResult()
        {
            Assert.AreEqual("Match result unavailable",
                M37InningsBreakAndResultPanel.FormatResultSummary(null));
        }
    }
}
