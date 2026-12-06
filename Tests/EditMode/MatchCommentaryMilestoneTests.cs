using NUnit.Framework;
using IPLLegends.Rules;
namespace IPLLegends.Tests
{
    public sealed class MatchCommentaryMilestoneTests
    {
        [Test] public void BatterFiftyCreatesMilestoneCall()
        {
            var context = new MatchCommentaryContext { strikerName="Aarav", previousBatterRuns=49, batterRuns=50, runs=70, totalOvers=20, legalBalls=60 };
            Assert.IsTrue(MatchCommentaryEngine.BuildMatchEvents(context).Exists(x => x.English.Contains("half-century")));
        }
        [Test] public void BatterCenturyTakesPriorityOverFifty()
        {
            var context = new MatchCommentaryContext { strikerName="Aarav", previousBatterRuns=99, batterRuns=100, runs=130, totalOvers=20, legalBalls=90 };
            var events = MatchCommentaryEngine.BuildMatchEvents(context);
            Assert.IsTrue(events.Exists(x => x.English.Contains("CENTURY")));
            Assert.IsFalse(events.Exists(x => x.English.Contains("half-century")));
        }
        [Test] public void TeamMilestoneTriggersOnlyWhenThresholdIsCrossed()
        {
            var context = new MatchCommentaryContext { previousTeamRuns=99, runs=100, totalOvers=20, legalBalls=60 };
            Assert.IsTrue(MatchCommentaryEngine.BuildMatchEvents(context).Exists(x => x.English.Contains("reaches 100")));
            context.previousTeamRuns=100;
            Assert.IsFalse(MatchCommentaryEngine.BuildMatchEvents(context).Exists(x => x.English.Contains("reaches 100")));
        }
        [Test] public void PartnershipFiftyTriggersOnlyWhenCrossed()
        {
            var context = new MatchCommentaryContext { previousPartnershipRuns=49, partnershipRuns=50, runs=80, totalOvers=20, legalBalls=60 };
            Assert.IsTrue(MatchCommentaryEngine.BuildMatchEvents(context).Exists(x => x.English.Contains("fifty-run partnership")));
            context.previousPartnershipRuns=50;
            Assert.IsFalse(MatchCommentaryEngine.BuildMatchEvents(context).Exists(x => x.English.Contains("fifty-run partnership")));
        }
        [Test] public void PartnershipEndReportsActualPartnershipRuns()
        {
            var context = new MatchCommentaryContext { partnershipEnded=true, endedPartnershipRuns=47, endedPartnershipBalls=31, runs=85, totalOvers=20, legalBalls=120 };
            Assert.IsTrue(MatchCommentaryEngine.BuildMatchEvents(context).Exists(x => x.English.Contains("47 valuable runs")));
        }
        [Test] public void CompletedOverReportsActualRunsAndWickets()
        {
            var context = new MatchCommentaryContext { overCompleted=true, overRuns=13, overWickets=1, overLegalBalls=6, legalBalls=12, runs=58, wickets=2, totalOvers=20 };
            Assert.IsTrue(MatchCommentaryEngine.BuildMatchEvents(context).Exists(x => x.English.Contains("End of over 2: 13 runs and 1 wicket")));
        }
        [Test] public void TightChaseAddsRequiredRunsAndBalls()
        {
            var context = new MatchCommentaryContext { target=220, runs=190, wickets=7, totalOvers=20, legalBalls=108 };
            Assert.IsTrue(MatchCommentaryEngine.BuildMatchEvents(context).Exists(x => x.English.Contains("30 needed from 12 balls")));
        }
        [Test] public void NoChasePressureLineWhenInningsIsComplete()
        {
            var context = new MatchCommentaryContext { target=220, runs=190, wickets=7, totalOvers=20, legalBalls=108, inningsComplete=true };
            Assert.IsFalse(MatchCommentaryEngine.BuildMatchEvents(context).Exists(x => x.English.Contains("needed from")));
        }
    }
}