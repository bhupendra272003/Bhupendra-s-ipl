using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class CricketPlayerBlockoutRigTests
    {
        [Test]
        public void RebuildingPlayerRigDoesNotDuplicateVisualRoot()
        {
            var root = new GameObject("PlayerRigTest");
            try
            {
                var rig = root.AddComponent<CricketPlayerBlockoutRig>();
                rig.BuildRig();
                rig.BuildRig();
                int generatedRoots = 0;
                foreach (Transform child in root.transform)
                    if (child.name == "__PlayerBlockoutVisual") generatedRoots++;
                Assert.AreEqual(1, generatedRoots);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ClearRigRemovesGeneratedVisuals()
        {
            var root = new GameObject("PlayerRigClearTest");
            try
            {
                var rig = root.AddComponent<CricketPlayerBlockoutRig>();
                rig.BuildRig();
                rig.ClearRig();
                Assert.IsNull(root.transform.Find("__PlayerBlockoutVisual"));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}