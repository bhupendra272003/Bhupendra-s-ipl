using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Resolves the active fielding-circle phase from a validated season profile and
    /// the authoritative legal-ball count. It does not invent rules for custom formats.
    /// </summary>
    public static class M33FieldingPhaseScheduleResolver
    {
        public static bool TryResolve(IPLSeasonRuleProfile profile, int inningsOvers,
            int legalBalls, out string phaseId, out int maxOutsideCircle)
        {
            phaseId = null;
            maxOutsideCircle = -1;
            if (profile == null || profile.matchRules == null ||
                inningsOvers < 1 || profile.matchRules.inningsOvers != inningsOvers ||
                profile.powerplayOvers < 1 || profile.powerplayOvers > inningsOvers ||
                profile.fieldersOutsidePowerplayLimit < 0 ||
                profile.fieldersOutsideAfterPowerplayLimit < 0 ||
                legalBalls < 0 || legalBalls > inningsOvers * 6)
                return false;

            try { profile.Validate(); }
            catch { return false; }

            bool powerplay = legalBalls < profile.powerplayOvers * 6;
            phaseId = profile.profileId + (powerplay ? "/powerplay" : "/after-powerplay");
            maxOutsideCircle = powerplay
                ? profile.fieldersOutsidePowerplayLimit
                : profile.fieldersOutsideAfterPowerplayLimit;
            return true;
        }
    }
}
