using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class CricketWorldBlockoutBuilderTests
    {
        [Test]
        public void GeneratedOutfieldAndPitchHaveStaticCollisionSurfaces()
        {
            var root = new GameObject("WorldBuilderTest");
            try
            {
                var builder = root.AddComponent<CricketWorldBlockoutBuilder>();
                builder.BuildWorld();

                var colliders = root.GetComponentsInChildren<MeshCollider>(true);
                bool hasOutfield = false;
                bool hasPitch = false;
                foreach (var collider in colliders)
                {
                    if (collider.gameObject.name == "Oval Outfield") hasOutfield = true;
                    if (collider.gameObject.name == "Central Prepared Pitch") hasPitch = true;
                }

                Assert.IsTrue(hasOutfield, "The outfield must stop the ball falling through the stadium.");
                Assert.IsTrue(hasPitch, "The prepared pitch must provide a ball collision surface.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RebuildingWorldReplacesGeneratedRootInsteadOfDuplicatingIt()
        {
            var root = new GameObject("WorldBuilderRepeatTest");
            try
            {
                var builder = root.AddComponent<CricketWorldBlockoutBuilder>();
                builder.BuildWorld();
                builder.BuildWorld();
                int generatedRoots = 0;
                foreach (Transform child in root.transform)
                    if (child.name == "__GeneratedCricketWorld") generatedRoots++;
                Assert.AreEqual(1, generatedRoots);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}