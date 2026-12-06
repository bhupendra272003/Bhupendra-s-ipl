using UnityEngine;
using UnityEngine.UI;
namespace IPLLegends.Presentation
{
    public sealed class MatchHudPresenter : MonoBehaviour
    {
        [Header("Score strip")]
        [SerializeField] private Text battingTeamText, scoreText, oversText, targetText, requiredRunRateText;
        [Header("Player cards")]
        [SerializeField] private Text strikerText, nonStrikerText, bowlerText, statusText;
        public void Render(MatchHudState state)
        {
            Set(battingTeamText, state.battingTeam);
            Set(scoreText, state.ScoreText);
            Set(oversText, $"{state.OversText} / {Mathf.Max(1, state.totalOvers)}");
            Set(targetText, state.target > 0 ? $"TARGET  {state.target}" : "TARGET  —");
            Set(requiredRunRateText, $"REQ. RR  {state.RequiredRunRateText}");
            Set(strikerText, FormatBatter(state.strikerName, state.strikerRuns, state.strikerBalls, true));
            Set(nonStrikerText, FormatBatter(state.nonStrikerName, state.nonStrikerRuns, state.nonStrikerBalls, false));
            Set(bowlerText, string.IsNullOrWhiteSpace(state.bowlerName) ? "BOWLER  —" :
                $"{state.bowlerName}  {state.bowlerWickets}/{state.bowlerRuns}  ({state.bowlerLegalBalls / 6}.{state.bowlerLegalBalls % 6})");
            Set(statusText, state.statusMessage);
        }
        private static string FormatBatter(string name, int runs, int balls, bool striker)
        {
            if (string.IsNullOrWhiteSpace(name)) return striker ? "STRIKER  —" : "NON-STRIKER  —";
            return $"{(striker ? "▶ " : string.Empty)}{name}  {runs} ({balls})";
        }
        private static void Set(Text target, string value)
        {
            if (target != null) target.text = value ?? string.Empty;
        }
    }
}
