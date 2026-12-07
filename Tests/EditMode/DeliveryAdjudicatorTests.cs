using System;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class DeliveryAdjudicatorTests
    {
        private static DeliveryAdjudicationInput Input() => new DeliveryAdjudicationInput
        {
            strikerId = "bat1", bowlerId = "bowl1", call = DeliveryCall.Fair
        };

        [Test]
        public void FairFourIsCreditedToBatter()
        {
            var input = Input();
            input.boundary = BoundaryResult.Four;
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(4, outcome.batterRuns);
            Assert.AreEqual(4, outcome.TotalRuns);
            Assert.IsTrue(outcome.IsLegalBall);
        }

        [Test]
        public void BoundaryBeforeGroundIsSix()
        {
            Assert.AreEqual(BoundaryResult.Six, DeliveryAdjudicator.ClassifyBoundary(false));
        }

        [Test]
        public void BoundaryAfterGroundIsFour()
        {
            Assert.AreEqual(BoundaryResult.Four, DeliveryAdjudicator.ClassifyBoundary(true));
        }

        [Test]
        public void WideIncludesPenaltyAndIsNotLegal()
        {
            var input = Input();
            input.call = DeliveryCall.Wide;
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(1, outcome.TotalRuns);
            Assert.IsFalse(outcome.IsLegalBall);
        }

        [Test]
        public void CompletedRunsOnWideAreAddedAsWides()
        {
            var input = Input();
            input.call = DeliveryCall.Wide;
            input.completedRuns = 2;
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(3, outcome.TotalRuns);
            Assert.AreEqual(2, outcome.extraRuns);
            Assert.AreEqual(0, outcome.batterRuns);
        }

        [Test]
        public void WideBoundaryAddsFourWideRunsPlusPenalty()
        {
            var input = Input();
            input.call = DeliveryCall.Wide;
            input.boundary = BoundaryResult.Four;
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(5, outcome.TotalRuns);
            Assert.AreEqual(0, outcome.batterRuns);
            Assert.AreEqual(4, outcome.extraRuns);
        }

        [Test]
        public void NoBallIncludesPenaltyAndCanAlsoCreditBatterRuns()
        {
            var input = Input();
            input.call = DeliveryCall.NoBall;
            input.batterRuns = 4;
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(5, outcome.TotalRuns);
            Assert.IsFalse(outcome.IsLegalBall);
        }

        [Test]
        public void ByeBoundaryIsCreditedAsExtras()
        {
            var input = Input();
            input.runningExtraType = ExtraType.Bye;
            input.boundary = BoundaryResult.Four;
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(0, outcome.batterRuns);
            Assert.AreEqual(4, outcome.extraRuns);
            Assert.AreEqual(0, outcome.BowlerConcededRuns);
        }

        [Test]
        public void CompletedRunsOnFairByeAreCountedAsExtras()
        {
            var input = Input();
            input.runningExtraType = ExtraType.Bye;
            input.completedRuns = 2;
            var outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(2, outcome.TotalRuns);
            Assert.AreEqual(0, outcome.batterRuns);
            Assert.AreEqual(2, outcome.extraRuns);
            Assert.AreEqual(0, outcome.BowlerConcededRuns);
            Assert.IsTrue(outcome.IsLegalBall);
        }

        [Test]
        public void CompletedRunsOnLegByeAreCountedAsExtras()
        {
            var input = Input();
            input.runningExtraType = ExtraType.LegBye;
            input.completedRuns = 3;
            var outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(3, outcome.TotalRuns);
            Assert.AreEqual(0, outcome.batterRuns);
            Assert.AreEqual(0, outcome.BowlerConcededRuns);
        }

        [Test]
        public void CompletedRunsOnNoBallByeIncludeOnlyPenaltyInBowlerFigures()
        {
            var input = Input();
            input.call = DeliveryCall.NoBall;
            input.runningExtraType = ExtraType.Bye;
            input.completedRuns = 2;
            var outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(3, outcome.TotalRuns);
            Assert.AreEqual(1, outcome.BowlerConcededRuns);
            Assert.IsTrue(outcome.IsNoBall);
        }

        [Test]
        public void NoBallByesKeepByeRunsOffBowlerAndAddNoBallPenalty()
        {
            var input = Input();
            input.call = DeliveryCall.NoBall;
            input.runningExtraType = ExtraType.Bye;
            input.runningExtraRuns = 2;
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(3, outcome.TotalRuns);
            Assert.AreEqual(1, outcome.BowlerConcededRuns);
            Assert.AreEqual(ExtraType.Bye, outcome.extraType);
            Assert.IsTrue(outcome.IsNoBall);
            Assert.IsFalse(outcome.IsLegalBall);
        }

        [Test]
        public void NoBallBoundaryByesAreFourPlusPenaltyAndNotChargedAsBowlerRuns()
        {
            var input = Input();
            input.call = DeliveryCall.NoBall;
            input.runningExtraType = ExtraType.Bye;
            input.boundary = BoundaryResult.Four;
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.AreEqual(5, outcome.TotalRuns);
            Assert.AreEqual(1, outcome.BowlerConcededRuns);
        }

        [TestCase(WicketKind.Bowled)]
        [TestCase(WicketKind.LBW)]
        [TestCase(WicketKind.Stumped)]
        [TestCase(WicketKind.HitWicket)]
        public void NonFieldingDismissalsAreAcceptedOnFairDelivery(WicketKind kind)
        {
            var input = Input(); input.isWicket = true; input.wicketKind = kind; input.dismissedPlayerId = "bat1";
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(input);
            Assert.IsTrue(outcome.isWicket); Assert.AreEqual(kind, outcome.wicketKind);
            Assert.AreEqual("bat1", outcome.dismissedPlayerId);
        }

        [TestCase(WicketKind.Bowled)]
        [TestCase(WicketKind.LBW)]
        [TestCase(WicketKind.Stumped)]
        [TestCase(WicketKind.HitWicket)]
        public void NonFieldingDismissalsAreRejectedOnNoBall(WicketKind kind)
        {
            var input = Input(); input.call = DeliveryCall.NoBall; input.isWicket = true;
            input.wicketKind = kind; input.dismissedPlayerId = "bat1";
            Assert.Throws<InvalidOperationException>(() => DeliveryAdjudicator.Adjudicate(input));
        }

        [Test]
        public void CatchRequiresCleanControlBeforeGroundContact()
        {
            Assert.IsTrue(DeliveryAdjudicator.IsCatchOut(true, false));
            Assert.IsFalse(DeliveryAdjudicator.IsCatchOut(true, true));
            Assert.IsFalse(DeliveryAdjudicator.IsCatchOut(false, false));
        }

        [Test]
        public void RunOutRequiresWicketBrokenBeforeGrounding()
        {
            Assert.IsTrue(DeliveryAdjudicator.IsRunOut(true, false));
            Assert.IsFalse(DeliveryAdjudicator.IsRunOut(true, true));
            Assert.IsFalse(DeliveryAdjudicator.IsRunOut(false, false));
        }

        [Test]
        public void CatchOnNoBallIsRejected()
        {
            var input = Input();
            input.call = DeliveryCall.NoBall;
            input.isWicket = true;
            input.wicketKind = WicketKind.Caught;
            input.dismissedPlayerId = "bat1";
            Assert.Throws<InvalidOperationException>(() => DeliveryAdjudicator.Adjudicate(input));
        }

        [Test]
        public void RunOutOnNoBallIsAllowed()
        {
            var input = Input();
            input.call = DeliveryCall.NoBall;
            input.isWicket = true;
            input.wicketKind = WicketKind.RunOut;
            input.dismissedPlayerId = "bat1";
            Assert.IsTrue(DeliveryAdjudicator.Adjudicate(input).isWicket);
        }

        [Test]
        public void ObstructingFieldDoesNotCreditBowlerWithWicket()
        {
            var input = Input();
            input.isWicket = true;
            input.wicketKind = WicketKind.ObstructingField;
            input.dismissedPlayerId = "bat1";
            Assert.IsFalse(DeliveryAdjudicator.Adjudicate(input).CreditsBowlerWithWicket);
        }

        [Test]
        public void InvalidDismissalOnWideIsRejected()
        {
            var input = Input();
            input.call = DeliveryCall.Wide;
            input.isWicket = true;
            input.wicketKind = WicketKind.Caught;
            input.dismissedPlayerId = "bat1";
            Assert.Throws<InvalidOperationException>(() => DeliveryAdjudicator.Adjudicate(input));
        }

        [Test]
        public void MissingDismissedPlayerIsRejected()
        {
            var input = Input();
            input.isWicket = true;
            input.wicketKind = WicketKind.Bowled;
            Assert.Throws<InvalidOperationException>(() => DeliveryAdjudicator.Adjudicate(input));
        }
    }
}