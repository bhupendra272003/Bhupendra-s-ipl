using IPLLegends.Rules;

namespace IPLLegends.Presentation
{
    /// <summary>Stable mapping between the settings dropdown and commentary language.</summary>
    public static class CommentaryLanguageSelection
    {
        public static MatchCommentaryLanguage FromDropdownIndex(int index)
        {
            switch (index)
            {
                case 1: return MatchCommentaryLanguage.Hindi;
                case 2: return MatchCommentaryLanguage.English;
                default: return MatchCommentaryLanguage.HindiEnglish;
            }
        }

        public static int ToDropdownIndex(MatchCommentaryLanguage language)
        {
            switch (language)
            {
                case MatchCommentaryLanguage.Hindi: return 1;
                case MatchCommentaryLanguage.English: return 2;
                default: return 0;
            }
        }
    }
}