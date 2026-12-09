namespace IPLLegends.Presentation
{
    /// <summary>Combines physical contact and safe-zone overlap into crease grounding evidence.</summary>
    public static class CreaseGroundingPolicy
    {
        public static bool IsGroundedBehindCrease(bool hasGroundContact, bool anyGroundingPartOverlapsSafeZone)
        {
            return hasGroundContact && anyGroundingPartOverlapsSafeZone;
        }
    }
}
