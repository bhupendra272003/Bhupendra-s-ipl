using System;
using IPLLegends.Core;
using IPLLegends.Rules;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IPLLegends.Tests
{
    public sealed class MatchRulesetAssetIntegrityTests
    {
        [TestCase("Assets/Game/Data/Rulesets/ipl-legends-5-over-v1.json", 5, 1)]
        [TestCase("Assets/Game/Data/Rulesets/ipl-legends-10-over-v1.json", 10, 2)]
        [TestCase("Assets/Game/Data/Rulesets/ipl-legends-20-over-v1.json", 20, 4)]
        public void BundledRulesetAssetMatchesFormatAndBowlingQuota(
            string assetPath, int expectedInningsOvers, int expectedBowlerQuota)
        {
            TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
            Assert.IsNotNull(asset, "Ruleset JSON asset is missing: " + assetPath);

            MatchRuleset ruleset = JsonUtility.FromJson<MatchRuleset>(asset.text);
            Assert.IsNotNull(ruleset, "Ruleset JSON could not be deserialized: " + assetPath);

            Assert.DoesNotThrow(() => ruleset.Validate(),
                "Ruleset asset violates MatchRuleset validation: " + assetPath);
            Assert.AreEqual(expectedInningsOvers, ruleset.inningsOvers);
            Assert.AreEqual((MatchFormat)expectedInningsOvers, ruleset.format);
            Assert.AreEqual(6, ruleset.ballsPerOver);
            Assert.AreEqual(expectedBowlerQuota, ruleset.maxOversPerBowler);
            Assert.AreEqual(BowlingRules.GetMaxOversPerBowler(ruleset.inningsOvers),
                ruleset.maxOversPerBowler);
        }

        [Test]
        public void RulesetRejectsBowlerQuotaThatDisagreesWithTheSharedPolicy()
        {
            var invalid = new MatchRuleset
            {
                rulesetId = "invalid-quota-fixture",
                version = 1,
                format = MatchFormat.FiveOvers,
                inningsOvers = 5,
                ballsPerOver = 6,
                maxOversPerBowler = 4,
                squadLimit = 25,
                playingXISize = 11,
                overseasSquadLimit = 8,
                overseasPlayingXILimit = 4,
                usesImpactPlayer = false
            };

            Assert.Throws<InvalidOperationException>(() => invalid.Validate());
        }
    }
}
