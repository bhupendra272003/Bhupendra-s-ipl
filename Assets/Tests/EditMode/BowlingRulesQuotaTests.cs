using System;
using NUnit.Framework;
using IPLLegends.Rules;

namespace IPLLegends.Tests
{
    public sealed class BowlingRulesQuotaTests
    {
        [TestCase(5, 1)]
        [TestCase(10, 2)]
        [TestCase(20, 4)]
        public void ReturnsConfiguredPerBowlerOverLimit(int inningsOvers, int expectedLimit)
        {
            Assert.AreEqual(expectedLimit, BowlingRules.GetMaxOversPerBowler(inningsOvers));
        }

        [TestCase(5, 0, true)]
        [TestCase(5, 1, false)]
        [TestCase(10, 1, true)]
        [TestCase(10, 2, false)]
        [TestCase(20, 3, true)]
        [TestCase(20, 4, false)]
        public void EnforcesQuotaAtOverBoundary(int inningsOvers, int completedOvers, bool expected)
        {
            Assert.AreEqual(expected, BowlingRules.CanStartOver(inningsOvers, completedOvers));
        }

        [Test]
        public void RejectsNegativeCompletedOversAndUnsupportedFormat()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BowlingRules.CanStartOver(5, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => BowlingRules.GetMaxOversPerBowler(8));
        }

        [Test]
        public void EnsureCanStartOverThrowsWhenQuotaIsExhausted()
        {
            Assert.Throws<InvalidOperationException>(() => BowlingRules.EnsureCanStartOver(5, 1));
            Assert.Throws<InvalidOperationException>(() => BowlingRules.EnsureCanStartOver(10, 2));
            Assert.Throws<InvalidOperationException>(() => BowlingRules.EnsureCanStartOver(20, 4));
        }
    }
}
