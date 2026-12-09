using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class GraphicsQualitySettingsTests
    {
        private const string PreferenceKey = "IPL.Graphics.High";
        private GameObject host;
        private FrontEndSceneController controller;

        private ShadowQuality previousShadows;
        private ShadowResolution previousShadowResolution;
        private float previousShadowDistance;
        private int previousAntiAliasing;
        private float previousLodBias;
        private int previousPixelLightCount;
        private AnisotropicFiltering previousAnisotropicFiltering;
        private int previousVSyncCount;
        private int previousTargetFrameRate;

        [SetUp]
        public void SetUp()
        {
            previousShadows = QualitySettings.shadows;
            previousShadowResolution = QualitySettings.shadowResolution;
            previousShadowDistance = QualitySettings.shadowDistance;
            previousAntiAliasing = QualitySettings.antiAliasing;
            previousLodBias = QualitySettings.lodBias;
            previousPixelLightCount = QualitySettings.pixelLightCount;
            previousAnisotropicFiltering = QualitySettings.anisotropicFiltering;
            previousVSyncCount = QualitySettings.vSyncCount;
            previousTargetFrameRate = UnityEngine.Application.targetFrameRate;

            PlayerPrefs.DeleteKey(PreferenceKey);
            host = new GameObject("GraphicsQualitySettingsTests");
            controller = host.AddComponent<FrontEndSceneController>();
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null)
                UnityEngine.Object.DestroyImmediate(host);

            QualitySettings.shadows = previousShadows;
            QualitySettings.shadowResolution = previousShadowResolution;
            QualitySettings.shadowDistance = previousShadowDistance;
            QualitySettings.antiAliasing = previousAntiAliasing;
            QualitySettings.lodBias = previousLodBias;
            QualitySettings.pixelLightCount = previousPixelLightCount;
            QualitySettings.anisotropicFiltering = previousAnisotropicFiltering;
            QualitySettings.vSyncCount = previousVSyncCount;
            UnityEngine.Application.targetFrameRate = previousTargetFrameRate;
            PlayerPrefs.DeleteKey(PreferenceKey);
        }

        [Test]
        public void LowProfile_AppliesPerformanceSettings_AndPersistsChoice()
        {
            ApplyProfile(false);

            Assert.That(QualitySettings.shadows, Is.EqualTo(ShadowQuality.Disable));
            Assert.That(QualitySettings.shadowDistance, Is.EqualTo(0f));
            Assert.That(QualitySettings.antiAliasing, Is.EqualTo(0));
            Assert.That(QualitySettings.lodBias, Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(QualitySettings.pixelLightCount, Is.EqualTo(1));
            Assert.That(QualitySettings.anisotropicFiltering, Is.EqualTo(AnisotropicFiltering.Disable));
            Assert.That(QualitySettings.vSyncCount, Is.EqualTo(0));
            Assert.That(UnityEngine.Application.targetFrameRate, Is.EqualTo(30));
            Assert.That(PlayerPrefs.GetInt(PreferenceKey, -1), Is.EqualTo(0));
        }

        [Test]
        public void HighProfile_AppliesEnhancedSettings_AndPersistsChoice()
        {
            ApplyProfile(true);

            Assert.That(QualitySettings.shadows, Is.EqualTo(ShadowQuality.All));
            Assert.That(QualitySettings.shadowResolution, Is.EqualTo(ShadowResolution.High));
            Assert.That(QualitySettings.shadowDistance, Is.EqualTo(90f));
            Assert.That(QualitySettings.antiAliasing, Is.EqualTo(2));
            Assert.That(QualitySettings.lodBias, Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(QualitySettings.pixelLightCount, Is.EqualTo(4));
            Assert.That(QualitySettings.anisotropicFiltering, Is.EqualTo(AnisotropicFiltering.Enable));
            Assert.That(QualitySettings.vSyncCount, Is.EqualTo(0));
            Assert.That(UnityEngine.Application.targetFrameRate, Is.EqualTo(60));
            Assert.That(PlayerPrefs.GetInt(PreferenceKey, -1), Is.EqualTo(1));
        }

        private void ApplyProfile(bool high)
        {
            typeof(FrontEndSceneController)
                .GetField("highGraphics", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(controller, high);

            typeof(FrontEndSceneController)
                .GetMethod("ApplyGraphicsQuality", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(controller, new object[] { true });
        }
    }
}
