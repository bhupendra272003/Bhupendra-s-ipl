using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using IPLLegends.Presentation;

namespace IPLLegends.Tests.PlayMode
{
    public sealed class M33MatchTouchHudFontPlayModeTests
    {
        [Test]
        public void HudCreatesTextWithUnity6BuiltinFont()
        {
            GameObject root = new GameObject("M33 HUD font regression");
            try
            {
                MethodInfo makeText = typeof(M33MatchTouchHud).GetMethod(
                    "MakeText", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.IsNotNull(makeText, "The HUD text factory must remain available.");

                object[] arguments =
                {
                    "FontProbe",
                    root.transform,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    new Vector2(200f, 40f),
                    18,
                    TextAnchor.MiddleCenter
                };
                Text text = makeText.Invoke(null, arguments) as Text;

                Assert.IsNotNull(text);
                Assert.IsNotNull(text.font,
                    "Unity 6 returned no font for the M33 runtime HUD text.");
                Assert.AreNotEqual("Arial", text.font.name,
                    "The HUD must not request Unity's removed Arial built-in font.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}