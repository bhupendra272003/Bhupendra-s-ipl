using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace IPLLegends.Tests
{
    public sealed class BCRBrandingAssetTests
    {
        private const string ResourceAssetPath = "Assets/Resources/BCRGroupLogo.png";
        private const string ResourceName = "BCRGroupLogo";
        private const string CanonicalLogoPath = "bcr logo.png";

        [Test]
        public void OfficialLogoIsImportedAtTheRuntimeResourcesPath()
        {
            Assert.IsTrue(File.Exists(ResourceAssetPath),
                "The official BCR Group logo must exist at " + ResourceAssetPath + ".");

            Texture2D imported = AssetDatabase.LoadAssetAtPath<Texture2D>(ResourceAssetPath);
            Assert.IsNotNull(imported,
                "Unity must import BCRGroupLogo.png as a Texture2D.");
            Assert.Greater(imported.width, 0);
            Assert.Greater(imported.height, 0);
        }

        [Test]
        public void BrandingOverlayCanLoadTheLogoByItsResourcesName()
        {
            Texture2D logo = Resources.Load<Texture2D>(ResourceName);
            Assert.IsNotNull(logo,
                "Resources.Load<Texture2D>(\"BCRGroupLogo\") must resolve the official crest.");
        }

        [Test]
        public void ResourcesLogoMatchesTheRepositoryCanonicalLogo()
        {
            Assert.IsTrue(File.Exists(CanonicalLogoPath),
                "The canonical project logo file is missing.");
            byte[] canonical = File.ReadAllBytes(CanonicalLogoPath);
            byte[] resource = File.ReadAllBytes(ResourceAssetPath);

            CollectionAssert.AreEqual(canonical, resource,
                "The Resources logo must remain byte-identical to the canonical BCR Group artwork.");
        }
    }
}
