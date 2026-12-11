using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class CricketPlayerAppearanceTests
    {
        [Test]
        public void AllTenFranchiseKitsGenerateDistinctRoleAwarePlayerVisuals()
        {
            string[] franchises = { "CSK", "DC", "GT", "KKR", "LSG", "MI", "PBKS", "RR", "RCB", "SRH" };
            GameObject host = new GameObject("M126_PlayerAppearanceTest");
            try
            {
                CricketPlayerBlockoutRig rig = host.AddComponent<CricketPlayerBlockoutRig>();
                var observedKitColors = new HashSet<Color>();
                foreach (string franchise in franchises)
                {
                    rig.ConfigureAppearance(franchise, CricketPlayerRole.Batter);
                    rig.BuildRig();
                    Transform visual = host.transform.Find("__PlayerBlockoutVisual");
                    Assert.IsNotNull(visual, franchise);
                    Assert.IsNotNull(visual.Find("Torso"), franchise + " torso");
                    observedKitColors.Add(visual.Find("Torso").GetComponent<Renderer>().sharedMaterial.color);
                    Assert.IsNotNull(visual.Find("Batting_Helmet"), franchise + " batting helmet");
                    Assert.IsNotNull(visual.Find("Helmet_Grill_Crossbar"), franchise + " helmet grill");
                    Assert.IsNotNull(visual.Find("Cricket_Bat_Blade"), franchise + " bat");
                    Assert.AreEqual(franchise, rig.FranchiseId);
                    Assert.AreEqual(CricketPlayerRole.Batter, rig.Role);
                }

                Assert.AreEqual(franchises.Length, observedKitColors.Count,
                    "Every franchise should have its own distinct kit colour.");

                rig.ConfigureAppearance("RR", CricketPlayerRole.Fielder);
                Transform fielder = host.transform.Find("__PlayerBlockoutVisual");
                Assert.IsNotNull(fielder.Find("Player_Cap"));
                Assert.IsNull(fielder.Find("Batting_Helmet"));
                Assert.IsNull(fielder.Find("Cricket_Bat_Blade"));
                Assert.AreEqual(CricketPlayerRole.Fielder, rig.Role);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void UnknownFranchiseUsesSafeFallbackKitAndKeepsRigBuildable()
        {
            GameObject host = new GameObject("M126_UnknownKitTest");
            try
            {
                CricketPlayerBlockoutRig rig = host.AddComponent<CricketPlayerBlockoutRig>();
                rig.ConfigureAppearance("UNKNOWN", CricketPlayerRole.Bowler);
                rig.BuildRig();
                Transform visual = host.transform.Find("__PlayerBlockoutVisual");
                Assert.IsNotNull(visual);
                Assert.IsNotNull(visual.Find("Player_Cap"));
                Assert.IsNull(visual.Find("Cricket_Bat_Blade"));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}