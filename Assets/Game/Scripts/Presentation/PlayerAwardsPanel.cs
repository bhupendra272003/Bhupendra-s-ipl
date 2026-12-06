using IPLLegends.Players;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>Simple uGUI award presenter; pass the season ledger after tournament aggregation is wired.</summary>
    public sealed class PlayerAwardsPanel : MonoBehaviour
    {
        [SerializeField] private Text playerOfTheMatchText;
        [SerializeField] private Text playerOfTheTournamentText;
        [SerializeField] private Text mvpText;

        public void PresentPlayerOfTheMatch(PlayerPerformanceLedger matchLedger, string matchId,
            string manualOverridePlayerId = null)
        {
            PlayerAwardResult result = PlayerAwardEngine.GetPlayerOfTheMatch(matchLedger, matchId, manualOverridePlayerId);
            if (playerOfTheMatchText != null) playerOfTheMatchText.text = Format(result, "Player of the Match");
        }

        public void PresentPlayerOfTheTournament(PlayerPerformanceLedger seasonLedger,
            string manualOverridePlayerId = null)
        {
            PlayerAwardResult result = PlayerAwardEngine.GetPlayerOfTheTournament(seasonLedger, manualOverridePlayerId);
            if (playerOfTheTournamentText != null) playerOfTheTournamentText.text = Format(result, "Player of the Tournament");
        }

        public void PresentMostValuablePlayer(PlayerPerformanceLedger seasonLedger,
            string manualOverridePlayerId = null)
        {
            PlayerAwardResult result = PlayerAwardEngine.GetMostValuablePlayer(seasonLedger, manualOverridePlayerId);
            if (mvpText != null) mvpText.text = Format(result, "Most Valuable Player");
        }

        private static string Format(PlayerAwardResult result, string title)
        {
            if (result == null) return title + "\nPending verified performance data";
            string name = string.IsNullOrWhiteSpace(result.displayName) ? result.playerId : result.displayName;
            return title + "\n" + name + "\nPerformance score: " + result.performanceScore.ToString("0.0") +
                (result.manuallyOverridden ? "\nManager selection" : "\n" + result.rationale);
        }
    }
}
