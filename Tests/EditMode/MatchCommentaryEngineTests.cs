using NUnit.Framework;
using IPLLegends.Rules;
namespace IPLLegends.Tests
{
    public sealed class MatchCommentaryEngineTests
    {
        private static MatchCommentaryContext Context() => new MatchCommentaryContext {
            strikerName = "Aarav", bowlerName = "Kabir", runs = 42, wickets = 2, legalBalls = 53, totalOvers = 20
        };
        [Test] public void FourHasHindiEnglishAndEnglishVariants()
        {
            var outcome = new DeliveryOutcome { strikerId="b1", bowlerId="p1", batterRuns=4 };
            var line = MatchCommentaryEngine.Build(outcome, Context());
            StringAssert.Contains("FOUR", line.HindiEnglish);
            StringAssert.Contains("चौका", line.Hindi);
            StringAssert.Contains("FOUR", line.English);
        }
        [Test] public void SixThatReachesTargetUsesWinningCommentary()
        {
            var outcome = new DeliveryOutcome { strikerId="b1", bowlerId="p1", batterRuns=6 };
            var context = Context(); context.target = 48; context.runs = 48;
            var line = MatchCommentaryEngine.Build(outcome, context);
            StringAssert.Contains("winning hit", line.English);
            StringAssert.Contains("winning six", line.HindiEnglish);
        }
        [Test] public void WicketNamesBatterBowlerAndDismissal()
        {
            var outcome = new DeliveryOutcome { strikerId="b1", bowlerId="p1", isWicket=true,
                wicketKind=WicketKind.Bowled, dismissedPlayerId="b1" };
            var line = MatchCommentaryEngine.Build(outcome, Context());
            StringAssert.Contains("Aarav", line.English); StringAssert.Contains("Kabir", line.English);
            StringAssert.Contains("Clean bowled", line.English);
        }
        [Test] public void WideAndNoBallHaveDifferentCalls()
        {
            var wide = new DeliveryOutcome { strikerId="b1", bowlerId="p1", extraType=ExtraType.Wide };
            var noBall = new DeliveryOutcome { strikerId="b1", bowlerId="p1", extraType=ExtraType.NoBall };
            Assert.AreNotEqual(MatchCommentaryEngine.Build(wide, Context()).English,
                MatchCommentaryEngine.Build(noBall, Context()).English);
        }
        [Test] public void NoBallByesCommentaryMentionsBothNoBallAndByeRuns()
        {
            var outcome = new DeliveryOutcome { strikerId="b1", bowlerId="p1",
                extraType=ExtraType.Bye, extraRuns=2, isNoBall=true };
            var line = MatchCommentaryEngine.Build(outcome, Context());
            StringAssert.Contains("No-ball plus byes", line.English);
            StringAssert.Contains("No-ball", line.HindiEnglish);
        }
        [Test] public void NoBallRunOutCommentaryExplainsDismissalStands()
        {
            var outcome = new DeliveryOutcome { strikerId="b1", bowlerId="p1", isNoBall=true,
                isWicket=true, wicketKind=WicketKind.RunOut, dismissedPlayerId="b1" };
            var line = MatchCommentaryEngine.Build(outcome, Context());
            StringAssert.Contains("No-ball, but the dismissal stands", line.English);
        }
        [Test] public void LanguageSelectionReturnsExpectedVariant()
        {
            var outcome = new DeliveryOutcome { strikerId="b1", bowlerId="p1", batterRuns=1 };
            var line = MatchCommentaryEngine.Build(outcome, Context());
            StringAssert.Contains("Single", line.For(MatchCommentaryLanguage.English));
            StringAssert.Contains("स्ट्राइक", line.For(MatchCommentaryLanguage.Hindi));
            StringAssert.Contains("strike", line.For(MatchCommentaryLanguage.HindiEnglish));
        }
    }
}