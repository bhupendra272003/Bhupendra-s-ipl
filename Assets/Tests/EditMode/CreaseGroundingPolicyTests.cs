using NUnit.Framework;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class CreaseGroundingPolicyTests
    {
        [Test]
        public void RemainsSafeWhenAnotherGroundingPartStillOverlaps()
        {
            // One bat/foot collider may exit while another remains grounded in the zone.
            Assert.IsTrue(CreaseGroundingPolicy.IsGroundedBehindCrease(true, true));
        }

        [Test]
        public void ReportsUnsafeWhenNoGroundingPartOverlaps()
        {
            Assert.IsFalse(CreaseGroundingPolicy.IsGroundedBehindCrease(true, false));
        }

        [Test]
        public void ProximityWithoutGroundContactIsNotSafeGrounding()
        {
            Assert.IsFalse(CreaseGroundingPolicy.IsGroundedBehindCrease(false, true));
        }

        [Test]
        public void MissingGroundContactAndOverlapIsNotSafeGrounding()
        {
            Assert.IsFalse(CreaseGroundingPolicy.IsGroundedBehindCrease(false, false));
        }
    }
}
