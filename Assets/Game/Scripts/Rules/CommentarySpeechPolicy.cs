namespace IPLLegends.Rules
{
    public enum CommentarySpeechPriority { Normal, Important }

    /// <summary>Only narrates high-value broadcast moments; routine balls stay visual.</summary>
    public static class CommentarySpeechPolicy
    {
        public static bool ShouldSpeak(CommentarySpeechPriority priority, bool voiceEnabled,
            bool voiceReady, string text)
        {
            return voiceEnabled && voiceReady && priority == CommentarySpeechPriority.Important
                && !string.IsNullOrWhiteSpace(text);
        }
    }
}