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
        private readonly Queue<string> feed = new Queue<string>();
        private string latest = "";
        public MatchCommentaryLanguage Language => language;
        public event Action<string> CommentaryChanged;

        public void Present(DeliveryOutcome outcome, MatchCommentaryContext context)
        {
            MatchCommentaryLine line = MatchCommentaryEngine.Build(outcome, context);
            latest = line.For(language);
            feed.Enqueue(latest);
            while (feed.Count > Mathf.Max(1, maximumFeedLines)) feed.Dequeue();
            Render();
            CommentaryChanged?.Invoke(latest);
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
            if (latestCommentaryText != null) latestCommentaryText.text = latest;
            if (commentaryFeedText != null)
            {
                var builder = new StringBuilder();
                foreach (string line in feed) { if (builder.Length > 0) builder.AppendLine(); builder.Append("• ").Append(line); }
                commentaryFeedText.text = builder.ToString();
            }
            if (languageLabel != null)
                languageLabel.text = language == MatchCommentaryLanguage.HindiEnglish ? "हिंदी + EN" :
                    language == MatchCommentaryLanguage.Hindi ? "हिंदी" : "ENGLISH";
        }
    }
}