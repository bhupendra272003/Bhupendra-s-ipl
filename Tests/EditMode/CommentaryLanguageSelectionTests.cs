using NUnit.Framework;
using IPLLegends.Rules;
using IPLLegends.Presentation;

namespace IPLLegends.Tests
{
    public sealed class CommentaryLanguageSelectionTests
    {
        [Test]
        public void DropdownIndicesMapToAllSupportedLanguages()
        {
            Assert.AreEqual(MatchCommentaryLanguage.HindiEnglish,
                CommentaryLanguageSelection.FromDropdownIndex(0));
            Assert.AreEqual(MatchCommentaryLanguage.Hindi,
                CommentaryLanguageSelection.FromDropdownIndex(1));
            Assert.AreEqual(MatchCommentaryLanguage.English,
                CommentaryLanguageSelection.FromDropdownIndex(2));
        }

        [Test]
        public void LanguageMapsBackToStableDropdownIndex()
        {
            Assert.AreEqual(0, CommentaryLanguageSelection.ToDropdownIndex(MatchCommentaryLanguage.HindiEnglish));
            Assert.AreEqual(1, CommentaryLanguageSelection.ToDropdownIndex(MatchCommentaryLanguage.Hindi));
            Assert.AreEqual(2, CommentaryLanguageSelection.ToDropdownIndex(MatchCommentaryLanguage.English));
        }

        [Test]
        public void UnknownDropdownIndexFallsBackToBilingual()
        {
            Assert.AreEqual(MatchCommentaryLanguage.HindiEnglish,
                CommentaryLanguageSelection.FromDropdownIndex(-1));
            Assert.AreEqual(MatchCommentaryLanguage.HindiEnglish,
                CommentaryLanguageSelection.FromDropdownIndex(99));
        }
    }
}