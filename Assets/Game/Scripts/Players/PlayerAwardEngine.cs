using System;
using System.Collections.Generic;

namespace IPLLegends.Players
{
    public enum PlayerAwardType { PlayerOfTheMatch, PlayerOfTheTournament, MostValuablePlayer, OrangeCap, PurpleCap, EmergingPlayer }
    [Serializable]
    public sealed class PlayerAwardResult
    {
        public PlayerAwardType awardType;
        public string playerId;
        public string displayName;
        public float performanceScore;
        public string rationale;
        public bool manuallyOverridden;
    }

    /// <summary>Transparent offline award scoring; managers may override the suggested winner.</summary>
    public static class PlayerAwardEngine
    {
        public static PlayerAwardResult GetPlayerOfTheMatch(PlayerPerformanceLedger ledger, string matchId,
            string manualOverridePlayerId = null)
        {
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (!string.IsNullOrWhiteSpace(manualOverridePlayerId))
            {
                MatchPlayerPerformance chosen = FindMatchPlayer(ledger, matchId, manualOverridePlayerId);
                if (chosen != null) return Build(PlayerAwardType.PlayerOfTheMatch, chosen, ScoreMatch(chosen), true);
            }
            MatchPlayerPerformance best = null;
            float bestScore = 0f;
            foreach (var item in ledger.MatchHistory)
            {
                if (item.matchId != matchId) continue;
                float score = ScoreMatch(item);
                if (best == null || score > bestScore || (Math.Abs(score - bestScore) < 0.001f && TieBreak(item, best) < 0))
                { best = item; bestScore = score; }
            }
            return best == null || bestScore <= 0f ? null : Build(PlayerAwardType.PlayerOfTheMatch, best, bestScore, false);
        }

        public static PlayerAwardResult GetPlayerOfTheTournament(PlayerPerformanceLedger ledger,
            string manualOverridePlayerId = null)
        {
            return GetSeasonAward(ledger, PlayerAwardType.PlayerOfTheTournament, manualOverridePlayerId);
        }

        public static PlayerAwardResult GetMostValuablePlayer(PlayerPerformanceLedger ledger,
            string manualOverridePlayerId = null)
        {
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            var players = ledger.GetTournamentPlayerTotals();
            PlayerPerformanceRecord best = null;
            float bestScore = 0f;
            foreach (var player in players)
            {
                float score = ScoreMvp(player);
                if (best == null || score > bestScore ||
                    (Math.Abs(score - bestScore) < 0.001f && TieBreak(player, best) < 0))
                { best = player; bestScore = score; }
            }
            if (!string.IsNullOrWhiteSpace(manualOverridePlayerId))
                foreach (var player in players)
                    if (player.playerId == manualOverridePlayerId)
                        return Build(PlayerAwardType.MostValuablePlayer, player, ScoreMvp(player), true);
            return best == null || bestScore <= 0f ? null : Build(PlayerAwardType.MostValuablePlayer, best, bestScore, false);
        }

        public static PlayerAwardResult GetEmergingPlayer(PlayerPerformanceLedger ledger,
            Func<string, bool> isEligible, string manualOverridePlayerId = null)
        {
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            if (isEligible == null) throw new ArgumentNullException(nameof(isEligible));
            PlayerPerformanceRecord best = null;
            float bestScore = 0f;
            foreach (var player in ledger.GetTournamentPlayerTotals())
            {
                if (!isEligible(player.playerId)) continue;
                float score = ScoreSeason(player);
                if (best == null || score > bestScore ||
                    (Math.Abs(score - bestScore) < 0.001f && TieBreak(player, best) < 0))
                { best = player; bestScore = score; }
            }
            if (!string.IsNullOrWhiteSpace(manualOverridePlayerId))
                foreach (var player in ledger.GetTournamentPlayerTotals())
                    if (player.playerId == manualOverridePlayerId && isEligible(player.playerId))
                        return Build(PlayerAwardType.EmergingPlayer, player, ScoreSeason(player), true);
            return best == null || bestScore <= 0f ? null : Build(PlayerAwardType.EmergingPlayer, best, bestScore, false);
        }

        public static float ScoreMatch(MatchPlayerPerformance p)
        {
            if (p == null) return 0f;
            float batting = p.runs + (p.fours * 0.5f) + p.sixes +
                Math.Max(0f, p.StrikeRate - 100f) * Math.Min(p.ballsFaced, 30) * 0.025f;
            float bowling = p.wickets * 25f + p.dotBalls * 0.75f +
                (p.legalBallsBowled > 0 ? Math.Max(-12f, Math.Min(12f, (8f - p.Economy) * (p.legalBallsBowled / 6f))) : 0f);
            float fielding = p.catches * 8f + p.runOuts * 10f + p.stumpings * 8f + p.fieldingAssists * 3f;
            return batting + bowling + fielding;
        }

        public static float ScoreMvp(PlayerPerformanceRecord p)
        {
            if (p == null) return 0f;
            return p.fours * 2f + p.sixes * 3f + p.wickets * 20f + p.dotBalls +
                p.catches * 8f + p.stumpings * 8f + p.runOuts * 8f + p.fieldingAssists * 2f;
        }

        public static float ScoreSeason(PlayerPerformanceRecord p)
        {
            if (p == null) return 0f;
            float batting = p.runs + p.fours * 0.35f + p.sixes * 0.6f +
                Math.Max(0f, p.StrikeRate - 120f) * Math.Min(p.ballsFaced, 300) * 0.0125f;
            float bowling = p.wickets * 22f + p.dotBalls * 0.35f +
                (p.legalBallsBowled > 0 ? Math.Max(-30f, Math.Min(30f, (8f - p.Economy) * (p.legalBallsBowled / 6f) * 0.5f)) : 0f);
            float fielding = p.catches * 8f + p.runOuts * 10f + p.stumpings * 8f + p.fieldingAssists * 2f;
            return batting + bowling + fielding;
        }

        private static PlayerAwardResult GetSeasonAward(PlayerPerformanceLedger ledger, PlayerAwardType type, string manualId)
        {
            if (ledger == null) throw new ArgumentNullException(nameof(ledger));
            PlayerPerformanceRecord best = null;
            float bestScore = 0f;
            var seasonPlayers = ledger.GetTournamentPlayerTotals();
            foreach (var player in seasonPlayers)
            {
                float score = ScoreSeason(player);
                if (best == null || score > bestScore ||
                    (Math.Abs(score - bestScore) < 0.001f && TieBreak(player, best) < 0))
                { best = player; bestScore = score; }
            }
            if (!string.IsNullOrWhiteSpace(manualId))
                foreach (var player in seasonPlayers)
                    if (player.playerId == manualId) return Build(type, player, ScoreSeason(player), true);
            return best == null || bestScore <= 0f ? null : Build(type, best, bestScore, false);
        }

        private static MatchPlayerPerformance FindMatchPlayer(PlayerPerformanceLedger ledger, string matchId, string playerId)
        {
            foreach (var p in ledger.MatchHistory) if (p.matchId == matchId && p.playerId == playerId) return p;
            return null;
        }
        private static int TieBreak(PlayerPerformanceRecord a, PlayerPerformanceRecord b)
        {
            int result = b.runs.CompareTo(a.runs);
            if (result != 0) return result;
            result = b.wickets.CompareTo(a.wickets);
            if (result != 0) return result;
            result = b.FieldingImpact.CompareTo(a.FieldingImpact);
            if (result != 0) return result;
            return string.Compare(a.playerId, b.playerId, StringComparison.Ordinal);
        }

        private static int TieBreak(MatchPlayerPerformance a, MatchPlayerPerformance b)
        {
            int result = b.runs.CompareTo(a.runs);
            if (result != 0) return result;
            result = b.wickets.CompareTo(a.wickets);
            if (result != 0) return result;
            return string.Compare(a.playerId, b.playerId, StringComparison.Ordinal);
        }
        private static PlayerAwardResult Build(PlayerAwardType type, MatchPlayerPerformance p, float score, bool manual)
        {
            return new PlayerAwardResult { awardType = type, playerId = p.playerId, displayName = p.displayName,
                performanceScore = score, rationale = Explain(p), manuallyOverridden = manual };
        }
        private static PlayerAwardResult Build(PlayerAwardType type, PlayerPerformanceRecord p, float score, bool manual)
        {
            return new PlayerAwardResult { awardType = type, playerId = p.playerId, displayName = p.displayName,
                performanceScore = score, rationale = p.runs + " runs, " + p.wickets + " wickets, " +
                p.FieldingDismissals + " fielding dismissals", manuallyOverridden = manual };
        }
        private static string Explain(MatchPlayerPerformance p)
        {
            return p.runs + " runs, " + p.wickets + " wickets, " +
                (p.catches + p.runOuts + p.stumpings) + " fielding dismissals";
        }
    }
}
