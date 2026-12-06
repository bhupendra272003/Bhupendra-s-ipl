using System;
using System.Collections.Generic;
using System.Text;
using IPLLegends.Rules;
using UnityEngine;
using UnityEngine.UI;
namespace IPLLegends.Presentation
{
    public sealed class MatchCommentaryPresenter : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private Text latestCommentaryText;
        [SerializeField] private Text commentaryFeedText;
        [SerializeField] private Text languageLabel;
        [Header("Language")]
        [SerializeField] private MatchCommentaryLanguage language = MatchCommentaryLanguage.HindiEnglish;
        [SerializeField, Min(1)] private int maximumFeedLines = 8;
        private readonly Queue<MatchCommentaryLine> feed = new Queue<MatchCommentaryLine>();
        private MatchCommentaryLine latest;
        public MatchCommentaryLanguage Language => language;
        public event Action<string> CommentaryChanged;

        public void Present(DeliveryOutcome outcome, MatchCommentaryContext context)
        {
            PresentLine(MatchCommentaryEngine.Build(outcome, context));
        }

        public void Present(DeliveryOutcome outcome, MatchCommentaryContext context,
            IList<MatchCommentaryLine> additionalEvents)
        {
            Present(outcome, context);
            if (additionalEvents == null) return;
            for (int i = 0; i < additionalEvents.Count; i++)
                PresentLine(additionalEvents[i]);
        }

        private void PresentLine(MatchCommentaryLine line)
        {
            if (line == null) return;
            latest = line;
            feed.Enqueue(line);
            while (feed.Count > Mathf.Max(1, maximumFeedLines)) feed.Dequeue();
            Render();
            CommentaryChanged?.Invoke(line.For(language));
        }
        public void SetLanguage(MatchCommentaryLanguage nextLanguage) { language = nextLanguage; Render(); }
        public void CycleLanguage()
        {
            language = language == MatchCommentaryLanguage.HindiEnglish ? MatchCommentaryLanguage.Hindi :
                language == MatchCommentaryLanguage.Hindi ? MatchCommentaryLanguage.English : MatchCommentaryLanguage.HindiEnglish;
            Render();
        }
        private void Render()
        {
            if (latestCommentaryText != null) latestCommentaryText.text = latest != null ? latest.For(language) : string.Empty;
            if (commentaryFeedText != null)
            {
                var builder = new StringBuilder();
                foreach (MatchCommentaryLine line in feed) { if (builder.Length > 0) builder.AppendLine(); builder.Append("• ").Append(line.For(language)); }
                commentaryFeedText.text = builder.ToString();
            }
            if (languageLabel != null)
                languageLabel.text = language == MatchCommentaryLanguage.HindiEnglish ? "हिंदी + EN" :
                    language == MatchCommentaryLanguage.Hindi ? "हिंदी" : "ENGLISH";
        }
    }
}