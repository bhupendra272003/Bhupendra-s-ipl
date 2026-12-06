using System.Collections.Generic;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class SuperOverCoordinatorTests
    {
        private static readonly List<string> CskPlayers = new List<string> { "c1", "c2", "c3", "c4", "c5" };
        private static readonly List<string> MiPlayers = new List<string> { "m1", "m2", "m3", "m4", "m5" };

        private static SuperOverCoordinator Create()
        {
            return new SuperOverCoordinator("CSK", "MI", "CSK", CskPlayers, MiPlayers);
        }

        private static SuperOverTeamNomination Nomination(string team, string b1, string b2, string b3,
            string bowler, string ball, string end)
        {
            return new SuperOverTeamNomination
            {
                teamId = team,
                batterIds = new List<string> { b1, b2, b3 },
                bowlerId = bowler,
                selectedBallId = ball,
                bowlingEndId = end
            };
        }

        private static void NominateRoundOne(SuperOverCoordinator game)
        {
            game.SetNomination(Nomination("CSK", "c1", "c2", "c3", "c4", "csk-ball", "north"));
            game.SetNomination(Nomination("MI", "m1", "m2", "m3", "m4", "mi-ball", "south"));
            game.StartRound();
        }

        private static void BowlDots(SuperOverCoordinator game, int count)
        {
            for (int i = 0; i < count; i++)
            {
                string striker = game.CurrentStrikerId;
                string bowler = game.CurrentInnings.bowlingTeamId == "CSK" ? "c4" : "m4";
                game.RecordDelivery(new DeliveryOutcome { strikerId = striker, bowlerId = bowler });
            }
        }

        [Test]
        public void TeamBattingSecondInRegulationBatsFirstInSuperOver()
        {
            var game = Create();
            NominateRoundOne(game);
            Assert.AreEqual("MI", game.FirstBattingTeamId);
            Assert.AreEqual("CSK", game.SecondBattingTeamId);
            Assert.AreEqual("m1", game.CurrentStrikerId);
            Assert.AreEqual("m2", game.CurrentNonStrikerId);
        }

        [Test]
        public void SuperOverEndsAfterSixLegalBallsAndTargetChaseCanFinishEarly()
        {
            var game = Create();
            NominateRoundOne(game);
            BowlDots(game, 6);
            Assert.AreEqual(SuperOverPhase.InningsBreak, game.Phase);
            game.StartSecondInnings();
            Assert.AreEqual(1, game.CurrentInnings.target);
            game.RecordDelivery(new DeliveryOutcome { strikerId = game.CurrentStrikerId, bowlerId = "m4", batterRuns = 1 });
            Assert.AreEqual(SuperOverPhase.MatchDecided, game.Phase);
            Assert.AreEqual("CSK", game.WinnerTeamId);
            Assert.AreEqual(1, game.RoundsPlayed);
            var tiedMatch = new MatchResult
            {
                firstBattingTeamId = "CSK", secondBattingTeamId = "MI",
                firstInningsRuns = 155, secondInningsRuns = 155,
                resultType = MatchResultType.Tie
            };
            game.ApplyToMatchResult(tiedMatch);
            Assert.AreEqual(MatchResultType.SuperOverWinner, tiedMatch.resultType);
            Assert.AreEqual("CSK", tiedMatch.winnerTeamId);
            Assert.AreEqual(1, tiedMatch.superOversPlayed);
        }

        [Test]
        public void OddCompletedRunsRotateTheActiveStriker()
        {
            var game = Create();
            NominateRoundOne(game);
            game.RecordDelivery(new DeliveryOutcome { strikerId = "m1", bowlerId = "c4", batterRuns = 1 });
            Assert.AreEqual("m2", game.CurrentStrikerId);
            Assert.AreEqual("m1", game.CurrentNonStrikerId);
        }

        [Test]
        public void DismissedOrUnnominatedPlayerCannotFillNextBatterSlot()
        {
            var game = Create();
            NominateRoundOne(game);
            game.RecordDelivery(new DeliveryOutcome
            {
                strikerId = "m1", bowlerId = "c4", isWicket = true,
                wicketKind = WicketKind.Bowled, dismissedPlayerId = "m1"
            });
            Assert.Throws<System.ArgumentException>(() => game.SetNextBatter("m1"));
            Assert.Throws<System.ArgumentException>(() => game.SetNextBatter("not-nominated"));
            game.SetNextBatter("m3");
            Assert.AreEqual("m3", game.CurrentStrikerId);
        }

        [Test]
        public void TwoWicketsEndInningsAndNextNominatedBatterFillsVacantSlot()
        {
            var game = Create();
            NominateRoundOne(game);
            game.RecordDelivery(new DeliveryOutcome
            {
                strikerId = "m1", bowlerId = "c4", isWicket = true,
                wicketKind = WicketKind.Bowled, dismissedPlayerId = "m1"
            });
            Assert.AreEqual(1, game.CurrentInnings.wickets);
            Assert.AreEqual("m2", game.CurrentStrikerId);
            game.SetNextBatter("m3");
            Assert.AreEqual("m3", game.CurrentStrikerId);
            game.RecordDelivery(new DeliveryOutcome
            {
                strikerId = "m3", bowlerId = "c4", isWicket = true,
                wicketKind = WicketKind.Bowled, dismissedPlayerId = "m3"
            });
            Assert.AreEqual(SuperOverPhase.InningsBreak, game.Phase);
            Assert.AreEqual(2, game.CurrentInnings.wickets);
        }

        [Test]
        public void WideAndNoBallDoNotConsumeOneOfSixLegalBalls()
        {
            var game = Create();
            NominateRoundOne(game);
            game.RecordDelivery(new DeliveryOutcome { strikerId = "m1", bowlerId = "c4", extraType = ExtraType.Wide, extraRuns = 1 });
            game.RecordDelivery(new DeliveryOutcome { strikerId = "m1", bowlerId = "c4", extraType = ExtraType.NoBall });
            game.RecordDelivery(new DeliveryOutcome { strikerId = "m1", bowlerId = "c4", extraType = ExtraType.Bye, extraRuns = 2, isNoBall = true });
            Assert.AreEqual(0, game.CurrentInnings.legalBalls);
            Assert.AreEqual(5, game.CurrentInnings.runs);
        }

        [Test]
        public void RepeatedTiedSuperOverAlternatesBattingOrderAndEnforcesAppendixFRestrictions()
        {
            var game = Create();
            NominateRoundOne(game);
            game.RecordDelivery(new DeliveryOutcome
            {
                strikerId = "m1", bowlerId = "c4", isWicket = true,
                wicketKind = WicketKind.Bowled, dismissedPlayerId = "m1"
            });
            game.SetNextBatter("m3");
            BowlDots(game, 5);
            game.StartSecondInnings();
            game.RecordDelivery(new DeliveryOutcome
            {
                strikerId = "c1", bowlerId = "m4", isWicket = true,
                wicketKind = WicketKind.Bowled, dismissedPlayerId = "c1"
            });
            game.SetNextBatter("c3");
            BowlDots(game, 5);
            Assert.AreEqual(SuperOverPhase.RoundTied, game.Phase);
            Assert.AreEqual(1, game.RoundsPlayed);

            game.BeginNextRound();
            Assert.AreEqual("CSK", game.FirstBattingTeamId);
            Assert.Throws<System.ArgumentException>(() =>
                game.SetNomination(Nomination("MI", "m1", "m2", "m3", "m5", "mi-ball", "north")));
            Assert.Throws<System.ArgumentException>(() =>
                game.SetNomination(Nomination("MI", "m2", "m3", "m5", "m4", "mi-ball", "north")));
            Assert.Throws<System.ArgumentException>(() =>
                game.SetNomination(Nomination("MI", "m2", "m3", "m5", "m5", "changed-ball", "north")));
            Assert.Throws<System.ArgumentException>(() =>
                game.SetNomination(Nomination("MI", "m2", "m3", "m5", "m5", "mi-ball", "south")));

            game.SetNomination(Nomination("CSK", "c2", "c3", "c5", "c5", "csk-ball", "south"));
            game.SetNomination(Nomination("MI", "m2", "m3", "m5", "m5", "mi-ball", "north"));
            game.StartRound();
            Assert.AreEqual(2, game.CurrentRoundNumber);
            Assert.AreEqual("c2", game.CurrentStrikerId);
        }

        [Test]
        public void OneUnsuccessfulReviewIsAllowedPerSuperOverInnings()
        {
            var game = Create();
            NominateRoundOne(game);
            Assert.IsTrue(game.RegisterUnsuccessfulReview());
            Assert.IsFalse(game.RegisterUnsuccessfulReview());
            BowlDots(game, 6);
            game.StartSecondInnings();
            Assert.AreEqual(0, game.UnsuccessfulReviewsUsed);
            Assert.IsTrue(game.RegisterUnsuccessfulReview());
        }

        [Test]
        public void AbandoningMidInningsPreservesPartialScoreAndLegalBalls()
        {
            var game = Create();
            NominateRoundOne(game);
            game.RecordDelivery(new DeliveryOutcome { strikerId = "m1", bowlerId = "c4", batterRuns = 2 });
            game.AbandonAsTie();
            Assert.AreEqual(SuperOverPhase.AbandonedAsTie, game.Phase);
            Assert.AreEqual(1, game.RoundsPlayed);
            Assert.IsTrue(game.Rounds[0].isAbandoned);
            Assert.AreEqual(2, game.Rounds[0].firstInningsRuns);
            Assert.AreEqual(1, game.Rounds[0].firstInningsLegalBalls);
        }

        [Test]
        public void SuperOverResultRejectsDifferentRegulationBattingOrder()
        {
            var game = Create();
            NominateRoundOne(game);
            BowlDots(game, 6);
            game.StartSecondInnings();
            BowlDots(game, 6);
            game.AbandonAsTie();
            var wrongOrder = new MatchResult
            {
                firstBattingTeamId = "MI", secondBattingTeamId = "CSK",
                firstInningsRuns = 100, secondInningsRuns = 100,
                resultType = MatchResultType.Tie
            };
            Assert.Throws<System.ArgumentException>(() => game.ApplyToMatchResult(wrongOrder));
        }

        [Test]
        public void AbandoningAfterATiedRoundDoesNotDuplicateRoundHistory()
        {
            var game = Create();
            NominateRoundOne(game);
            BowlDots(game, 6);
            game.StartSecondInnings();
            BowlDots(game, 6);
            Assert.AreEqual(1, game.RoundsPlayed);
            game.AbandonAsTie();
            Assert.AreEqual(1, game.RoundsPlayed);
            var match = new MatchResult
            {
                firstBattingTeamId = "CSK", secondBattingTeamId = "MI",
                firstInningsRuns = 120,
                secondInningsRuns = 120,
                resultType = MatchResultType.Tie
            };
            game.ApplyToMatchResult(match);
            Assert.IsTrue(match.superOverAbandoned);
            Assert.AreEqual(MatchResultType.Tie, match.resultType);
        }
    }
}