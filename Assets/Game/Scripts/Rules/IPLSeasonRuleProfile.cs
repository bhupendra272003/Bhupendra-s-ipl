using System;
using IPLLegends.Core;

namespace IPLLegends.Rules
{
    /// <summary>Season-specific IPL policy snapshot. Values must be reviewed against official season documents before use.</summary>
    [Serializable]
    public sealed class IPLSeasonRuleProfile
    {
        public int seasonYear;
        public string profileId;
        public int squadLimit;
        public int overseasSquadLimit;
        public int overseasPlayingXILimit;
        public long totalSalaryCapRupees;
        public long playerMatchFeeRupees;
        public int megaAuctionRetentionLimit;
        public int maximumCappedRetentions;
        public int maximumUncappedRetentions;
        public int powerplayOvers;
        public int fieldersOutsidePowerplayLimit;
        public int fieldersOutsideAfterPowerplayLimit;
        public int unsuccessfulPlayerReviewsPerInnings;
        public int playerReviewRequestWindowSeconds;
        public bool usesDls;
        public bool repeatsSuperOverUntilWinner;
        public bool usesImpactPlayer;
        public bool usesStrategicTimeouts;
        public int strategicTimeoutsPerInnings;
        public ImpactPlayerRuleset impactPlayerRules = new ImpactPlayerRuleset();
        public MatchRuleset matchRules = new MatchRuleset();

        public static IPLSeasonRuleProfile CreateIpl2026()
        {
            var impact = new ImpactPlayerRuleset
            {
                rulesetId = "ipl-impact-2025-27",
                enabled = true,
                nominatedSubstituteLimit = 5,
                impactPlayersPerTeamPerMatch = 1,
                latestEntryOver = 14,
                minimumOversPerSide = 10,
                overseasOnFieldLimit = 4,
                maximumBattersPerInnings = 11
            };
            var match = new MatchRuleset
            {
                rulesetId = "ipl-2026-t20",
                version = 1,
                format = MatchFormat.TwentyOvers,
                inningsOvers = 20,
                ballsPerOver = 6,
                maxOversPerBowler = 4,
                squadLimit = 25,
                playingXISize = 11,
                overseasSquadLimit = 8,
                overseasPlayingXILimit = 4,
                usesImpactPlayer = true,
                impactPlayerRules = impact,
                rulesDescription = "IPL 2026 T20 profile based on published 2026 playing conditions and 2025-27 player regulations."
            };
            return new IPLSeasonRuleProfile
            {
                seasonYear = 2026,
                profileId = "ipl-2026-v1",
                squadLimit = 25,
                overseasSquadLimit = 8,
                overseasPlayingXILimit = 4,
                totalSalaryCapRupees = 1510000000L,
                playerMatchFeeRupees = 750000L,
                megaAuctionRetentionLimit = 6,
                maximumCappedRetentions = 5,
                maximumUncappedRetentions = 2,
                powerplayOvers = 6,
                fieldersOutsidePowerplayLimit = 2,
                fieldersOutsideAfterPowerplayLimit = 5,
                unsuccessfulPlayerReviewsPerInnings = 2,
                playerReviewRequestWindowSeconds = 15,
                usesDls = true,
                repeatsSuperOverUntilWinner = true,
                usesImpactPlayer = true,
                usesStrategicTimeouts = true,
                strategicTimeoutsPerInnings = 2,
                impactPlayerRules = impact,
                matchRules = match
            };
        }

        public void Validate()
        {
            if (seasonYear < 2008 || string.IsNullOrWhiteSpace(profileId))
                throw new InvalidOperationException("A valid IPL season profile is required.");
            if (squadLimit < 11 || overseasSquadLimit < 0 || overseasPlayingXILimit < 0 ||
                overseasPlayingXILimit > 4 || overseasPlayingXILimit > 11)
                throw new InvalidOperationException("Squad or overseas limits are invalid.");
            if (matchRules == null) throw new InvalidOperationException("Match rules are required.");
            matchRules.Validate();
            if (matchRules.squadLimit != squadLimit || matchRules.overseasSquadLimit != overseasSquadLimit ||
                matchRules.overseasPlayingXILimit != overseasPlayingXILimit)
                throw new InvalidOperationException("Season and match squad policies must agree.");
            if (matchRules.usesImpactPlayer != usesImpactPlayer)
                throw new InvalidOperationException("Season and match Impact Player flags must agree.");
            if (usesImpactPlayer && (impactPlayerRules == null || !impactPlayerRules.enabled))
                throw new InvalidOperationException("Impact Player policy must be enabled for this season.");
            if (usesImpactPlayer && (matchRules.impactPlayerRules == null ||
                matchRules.impactPlayerRules.latestEntryOver != impactPlayerRules.latestEntryOver ||
                matchRules.impactPlayerRules.nominatedSubstituteLimit != impactPlayerRules.nominatedSubstituteLimit))
                throw new InvalidOperationException("Season and match Impact Player policies must agree.");
        }
    }
}
