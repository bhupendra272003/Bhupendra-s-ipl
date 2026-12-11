using NUnit.Framework;
using UnityEngine;
using IPLLegends.Franchise;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class StadiumPresentationControllerTests
    {
        [Test]
        public void EveryCataloguedHomeAndAlternateVenueBuildsAnOfflineStadiumShell()
        {
            GameObject host = new GameObject("M125_StadiumTestHost");
            try
            {
                StadiumPresentationController controller = host.AddComponent<StadiumPresentationController>();
                foreach (StadiumRecord venue in IPLStadiumCatalog.All)
                {
                    Assert.IsTrue(controller.Configure(venue.stadiumId), venue.stadiumId);
                    Assert.AreEqual(venue.stadiumId, controller.CurrentStadiumId);
                    Transform generated = host.transform.Find("M125_GeneratedStadium");
                    Assert.IsNotNull(generated, venue.stadiumId);
                    Transform bowl = generated.Find("SeatingBowl");
                    Assert.IsNotNull(bowl, venue.stadiumId);
                    Assert.GreaterOrEqual(bowl.childCount, 4, venue.stadiumId);
                    Assert.IsNotNull(generated.Find("VenueScoreboard"), venue.stadiumId);
                    Assert.AreEqual(4, generated.GetComponentsInChildren<MeshFilter>().Length,
                        "Four seating tiers should be generated for " + venue.stadiumId);
                }
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void UnknownVenueDoesNotReplaceTheCurrentlyConfiguredGround()
        {
            GameObject host = new GameObject("M125_InvalidVenueTestHost");
            try
            {
                StadiumPresentationController controller = host.AddComponent<StadiumPresentationController>();
                Assert.IsTrue(controller.Configure("sawai-mansingh"));
                Assert.IsFalse(controller.Configure("not-a-real-venue"));
                Assert.AreEqual("sawai-mansingh", controller.CurrentStadiumId);
                Assert.IsNotNull(host.transform.Find("M125_GeneratedStadium"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}