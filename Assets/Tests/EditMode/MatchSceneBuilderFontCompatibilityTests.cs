using System.IO;
using NUnit.Framework;

namespace IPLLegends.Tests
{
    public sealed class MatchSceneBuilderFontCompatibilityTests
    {
        private const string BuilderPath = "Assets/Editor/M33MatchSceneBuilder.cs";

        [Test]
        public void MatchSceneBuilderDoesNotUseRemovedArialBuiltinFont()
        {
            Assert.IsTrue(File.Exists(BuilderPath), "Match scene builder source is missing.");
            string source = File.ReadAllText(BuilderPath);

            StringAssert.DoesNotContain("Arial.ttf", source,
                "Unity 6 no longer supports Arial.ttf as a built-in font resource.");
        }

        [Test]
        public void EveryBuiltinFontLookupUsesLegacyRuntime()
        {
            Assert.IsTrue(File.Exists(BuilderPath), "Match scene builder source is missing.");
            string source = File.ReadAllText(BuilderPath);

            int lookupCount = CountOccurrences(source, "Resources.GetBuiltinResource<Font>");
            int compatibleFontCount = CountOccurrences(source, "\"LegacyRuntime.ttf\"");

            Assert.Greater(lookupCount, 0, "Expected at least one built-in font lookup.");
            Assert.AreEqual(lookupCount, compatibleFontCount,
                "Every built-in font lookup must use LegacyRuntime.ttf.");
        }

        private static int CountOccurrences(string source, string value)
        {
            int count = 0;
            int index = 0;
            while ((index = source.IndexOf(value, index, System.StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += value.Length;
            }
            return count;
        }
    }
}
