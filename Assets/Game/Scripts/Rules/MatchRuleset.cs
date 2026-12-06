using System;
using IPLLegends.Core;
namespace IPLLegends.Rules
{
    [Serializable]
    public sealed class MatchRuleset
    {
        public string rulesetId = "custom-t20-v1";
        public int version = 1;
        public MatchFormat format = MatchFormat.TwentyOvers;
        public int inningsOvers = 20;
        public int ballsPerOver = 6;
        public int maxOversPerBowler = 4;
        public int squadLimit = 25;
        public int playingXISize = 11;
        public int overseasSquadLimit = 8;
        public int overseasPlayingXILimit = 4;
        public bool usesImpactPlayer = false;\n        public ImpactPlayerRuleset impactPlayerRules = new ImpactPlayerRuleset();
        public string rulesDescription = "Custom offline T20 ruleset. Verify season-specific IPL regulations before release.";
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(rulesetId)) throw new ArgumentException("Ruleset id is required.", nameof(rulesetId));
            if (version < 1) throw new ArgumentOutOfRangeException(nameof(version));
            if (inningsOvers != (int)format) throw new InvalidOperationException("Innings overs must match the selected format.");
            if (ballsPerOver != 6) throw new InvalidOperationException("M1 supports six-ball overs only.");
            if (maxOversPerBowler != BowlingRules.GetMaxOversPerBowler(inningsOvers)) throw new InvalidOperationException("Bowler quota does not match IPL LEGENDS format policy.");
            if (squadLimit < playingXISize || playingXISize != 11) throw new InvalidOperationException("Squad must fit a standard XI of eleven players.");
            if (overseasSquadLimit < 0 || overseasPlayingXILimit < 0 || overseasPlayingXILimit > playingXISize) throw new InvalidOperationException("Overseas player limits are invalid.");\n            if (usesImpactPlayer && (impactPlayerRules == null || !impactPlayerRules.enabled)) throw new InvalidOperationException("Impact Player must be enabled in its season ruleset.");\n            if (usesImpactPlayer && impactPlayerRules.overseasOnFieldLimit != overseasPlayingXILimit) throw new InvalidOperationException("Impact Player overseas limit must match the playing XI limit.");
        }
    }
}
