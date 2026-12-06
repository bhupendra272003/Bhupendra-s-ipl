using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class MatchSessionSuperOverTests
    {
        private static readonly List<string> Csk = new List<string> { "c1", "c2", "c3", "c4", "c5" };
        private static readonly List<string> Mi = new List<string> { "m1", "m2", "m3", "m4", "m5" };

        private static void CompleteInnings(MatchSessionCoordinator match, string striker,
            string nonStriker, string bowlingPrefix)
        {
            for (int ball = 0; ball < 30; ball++)
            {
                string bowler = bowlingPrefix + (ball / 6 + 1);
                match.RegisterDelivery(new DeliveryOutcome { strikerId = striker, bowlerId = bowler }, nonStriker);
            }
            match.CloseInnings(striker, nonStriker);
        }

        [Test]
        public void CompletedTiedMatchCanRunAndFinalizeSuperOver()
        {
            var match = new MatchSessionCoordinator("tied-match", "CSK", "MI", "CSK", 5);
            match.Start();
            CompleteInnings(match, "c1", "c2", "m");
            match.StartSecondInnings();
            CompleteInnings(match, "m1", "m2", "c");
            Assert.AreEqual(MatchResultType.Tie, match.Result.resultType);

            var superOver = match.StartSuperOver(Csk, Mi);
            superOver.SetNomination(new SuperOverTeamNomination
            {
                teamId = "CSK", batterIds = new List<string> { "c1", "c2", "c3" },
                bowlerId = "c4", selectedBallId = "csk-ball", bowlingEndId = "north"
            });
            superOver.SetNomination(new SuperOverTeamNomination
            {
                teamId = "MI", batterIds = new List<string> { "m1", "m2", "m3" },
                bowlerId = "m4", selectedBallId = "mi-ball", bowlingEndId = "south"
            });
            superOver.StartRound();
            for (int i = 0; i < 6; i++)
                superOver.RecordDelivery(new DeliveryOutcome { strikerId = "m1", bowlerId = "c4" });
            superOver.StartSecondInnings();
            superOver.RecordDelivery(new DeliveryOutcome { strikerId = "c1", bowlerId = "m4", batterRuns = 1 });

            MatchResult result = match.FinalizeSuperOver();
            Assert.AreEqual(MatchResultType.SuperOverWinner, result.resultType);
            Assert.AreEqual("CSK", result.winnerTeamId);
            Assert.AreEqual(1, result.superOversPlayed);
            Assert.IsFalse(result.superOverAbandoned);
        }

        [Test]
        public void SuperOverCannotStartForAnUntiedMatch()
        {
            var match = new MatchSessionCoordinator("not-tied", "CSK", "MI", "CSK", 5);
            match.Start();
            Assert.Throws<System.InvalidOperationException>(() => match.StartSuperOver(Csk, Mi));
        }
    }
}