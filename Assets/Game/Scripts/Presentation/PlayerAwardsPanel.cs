using System;
using System.Collections.Generic;
using IPLLegends.Players;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>Renders match and season award suggestions from the shared offline performance ledger.</summary>
    public sealed class PlayerAwardsPanel : MonoBehaviour
    {
        [SerializeField] private Text playerOfTheMatchText;
        [SerializeField] private Text playerOfTheTournamentText;
        [SerializeField] private Text mvpText;
        [SerializeField] private Text orangeCapText;
        [SerializeField] private Text purpleCapText;
        [SerializeField] private Text emergingPlayerText;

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

        public void PresentOrangeCap(PlayerPerformanceLedger seasonLedger)
        {
            PresentLeaderboardAward(seasonLedger, PerformanceCategory.OrangeCap, orangeCapText, "Orange Cap", "runs");
        }

        public void PresentPurpleCap(PlayerPerformanceLedger seasonLedger)
        {
            PresentLeaderboardAward(seasonLedger, PerformanceCategory.PurpleCap, purpleCapText, "Purple Cap", "wickets");
        }

        /// <summary>Emerging-player eligibility is supplied by the selected season profile; it is never guessed.</summary>
        public void PresentEmergingPlayer(PlayerPerformanceLedger seasonLedger, Func<string, bool> eligibility,
            string manualOverridePlayerId = null)
        {
            if (emergingPlayerText == null) return;
            if (eligibility == null)
            {
                emergingPlayerText.text = "Emerging Player\nSeason eligibility rule not configured";
                return;
            }
            PlayerAwardResult result = PlayerAwardEngine.GetEmergingPlayer(seasonLedger, eligibility, manualOverridePlayerId);
            emergingPlayerText.text = Format(result, "Emerging Player");
        }

        public void PresentSeasonAwards(PlayerPerformanceLedger seasonLedger,
            Func<string, bool> emergingPlayerEligibility = null,
            string manualPlayerOfTournamentId = null, string manualMvpId = null,
            string manualEmergingPlayerId = null)
        {
            PresentPlayerOfTheTournament(seasonLedger, manualPlayerOfTournamentId);
            PresentMostValuablePlayer(seasonLedger, manualMvpId);
            PresentOrangeCap(seasonLedger);
            PresentPurpleCap(seasonLedger);
            PresentEmergingPlayer(seasonLedger, emergingPlayerEligibility, manualEmergingPlayerId);
        }

        private static void PresentLeaderboardAward(PlayerPerformanceLedger ledger, PerformanceCategory category,
            Text target, string title, string metric)
        {
            if (target == null) return;
            if (ledger == null)
            {
                target.text = title + "\nPending verified performance data";
                return;
            }
            List<LeaderboardEntry> entries = ledger.GetLeaderboard(category);
            if (entries.Count == 0)
            {
                target.text = title + "\nPending verified performance data";
                return;
            }
            PlayerPerformanceRecord player = entries[0].performance;
            string name = string.IsNullOrWhiteSpace(player.displayName) ? player.playerId : player.displayName;
            int value = category == PerformanceCategory.OrangeCap ? player.runs : player.wickets;
            target.text = title + "\n" + name + "\n" + value + " " + metric;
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