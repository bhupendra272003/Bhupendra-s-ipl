using System;
using System.Collections.Generic;
using IPLLegends.Franchise;

namespace IPLLegends.Tournament
{
    public enum TournamentRewardType
    {
        ChampionPrize,
        RunnerUpPrize,
        PlayoffParticipation,
        OrangeCap,
        PurpleCap,
        PlayerOfTheTournament,
        MostValuablePlayer,
        EmergingPlayer,
        PlayerOfTheMatch
    }

    [Serializable]
    public sealed class TournamentRewardProfile
    {
        public int schemaVersion = 1;
        public string currencyLabel = "INR";
        public long championPrize = 50000000;
        public long runnerUpPrize = 25000000;
        public long playoffParticipationPrize;
        public long orangeCapBonus = 500000;
        public long purpleCapBonus = 500000;
        public long playerOfTheTournamentBonus = 1000000;
        public long mostValuablePlayerBonus = 500000;
        public long emergingPlayerBonus = 250000;
        public long playerOfTheMatchBonus = 100000;

        public void Validate()
        {
            if (schemaVersion != 1) throw new ArgumentException("Unsupported tournament reward profile version.");
            if (string.IsNullOrWhiteSpace(currencyLabel) || currencyLabel.Trim().Length > 8)
                throw new ArgumentException("A short reward currency label is required.");
            if (championPrize < 0 || runnerUpPrize < 0 || playoffParticipationPrize < 0 ||
                orangeCapBonus < 0 || purpleCapBonus < 0 || playerOfTheTournamentBonus < 0 ||
                mostValuablePlayerBonus < 0 || emergingPlayerBonus < 0 || playerOfTheMatchBonus < 0)
                throw new ArgumentOutOfRangeException(nameof(championPrize), "In-game reward amounts cannot be negative.");
        }

        public long GetPlayerAwardBonus(TournamentRewardType type)
        {
            switch (type)
            {
                case TournamentRewardType.OrangeCap: return orangeCapBonus;
                case TournamentRewardType.PurpleCap: return purpleCapBonus;
                case TournamentRewardType.PlayerOfTheTournament: return playerOfTheTournamentBonus;
                case TournamentRewardType.MostValuablePlayer: return mostValuablePlayerBonus;
                case TournamentRewardType.EmergingPlayer: return emergingPlayerBonus;
                case TournamentRewardType.PlayerOfTheMatch: return playerOfTheMatchBonus;
                default: return 0;
            }
        }
    }

    [Serializable]
    public sealed class TournamentRewardTransaction
    {
        public string transactionId;
        public string tournamentId;
        public string seasonId;
        public string teamId;
        public string playerId;
        public string franchiseIdAtAward;
        public TournamentRewardType rewardType;
        public long amount;
        public long createdUtcTicks;
    }

    [Serializable]
    public sealed class PlayerTrophyRecord
    {
        public string trophyId;
        public string tournamentId;
        public string seasonId;
        public string playerId;
        public string franchiseIdAtAward;
        public TournamentRewardType awardType;
        public long rewardAmount;
        public long awardedUtcTicks;
    }

    [Serializable]
    public sealed class TournamentRewardLedgerSnapshot
    {
        public int schemaVersion = 1;
        public List<TournamentRewardTransaction> transactions = new List<TournamentRewardTransaction>();
        public List<PlayerTrophyRecord> playerTrophies = new List<PlayerTrophyRecord>();
    }

    /// <summary>
    /// Idempotent local reward history. Franchise prize earnings are tracked separately from
    /// the player auction purse and ordinary operating budget.
    /// </summary>
    public sealed class TournamentRewardLedger
    {
        private readonly List<TournamentRewardTransaction> transactions = new List<TournamentRewardTransaction>();
        private readonly List<PlayerTrophyRecord> playerTrophies = new List<PlayerTrophyRecord>();
        private readonly HashSet<string> transactionIds = new HashSet<string>(StringComparer.Ordinal);

        public IReadOnlyList<TournamentRewardTransaction> Transactions => transactions;
        public IReadOnlyList<PlayerTrophyRecord> PlayerTrophies => playerTrophies;
        public bool ContainsTransaction(string transactionId) =>
            !string.IsNullOrWhiteSpace(transactionId) && transactionIds.Contains(transactionId.Trim());

        public bool TryCreditFranchise(FranchiseRecord franchise, string teamId, string transactionId, string tournamentId,
            string seasonId, TournamentRewardType rewardType, long amount)
        {
            if (franchise == null) throw new ArgumentNullException(nameof(franchise));
            if (franchise.finance == null) throw new InvalidOperationException("Franchise finance is missing.");
            if (string.IsNullOrWhiteSpace(teamId)) throw new ArgumentException("Stable team ID is required.", nameof(teamId));
            ValidateTransaction(transactionId, tournamentId, amount);
            transactionId = transactionId.Trim();
            if (transactionIds.Contains(transactionId)) return false;

            long nextEarnings = checked(franchise.finance.tournamentPrizeEarnings + amount);
            var transaction = new TournamentRewardTransaction
            {
                transactionId = transactionId.Trim(), tournamentId = tournamentId.Trim(),
                seasonId = seasonId == null ? string.Empty : seasonId.Trim(),
                teamId = teamId.Trim(), franchiseIdAtAward = franchise.franchiseId ?? string.Empty,
                rewardType = rewardType, amount = amount, createdUtcTicks = DateTime.UtcNow.Ticks
            };
            franchise.finance.tournamentPrizeEarnings = nextEarnings;
            transactions.Add(transaction);
            transactionIds.Add(transaction.transactionId);
            return true;
        }

        public bool TryRecordPlayerAward(string transactionId, string tournamentId, string seasonId,
            string playerId, string franchiseIdAtAward, TournamentRewardType awardType, long rewardAmount)
        {
            if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Stable player ID is required.", nameof(playerId));
            ValidateTransaction(transactionId, tournamentId, rewardAmount);
            string normalizedId = transactionId.Trim();
            if (transactionIds.Contains(normalizedId)) return false;
            var transaction = new TournamentRewardTransaction
            {
                transactionId = normalizedId, tournamentId = tournamentId.Trim(),
                seasonId = seasonId == null ? string.Empty : seasonId.Trim(),
                playerId = playerId.Trim(), franchiseIdAtAward = franchiseIdAtAward ?? string.Empty,
                rewardType = awardType, amount = rewardAmount, createdUtcTicks = DateTime.UtcNow.Ticks
            };
            var trophy = new PlayerTrophyRecord
            {
                trophyId = normalizedId, tournamentId = transaction.tournamentId, seasonId = transaction.seasonId,
                playerId = transaction.playerId, franchiseIdAtAward = transaction.franchiseIdAtAward,
                awardType = awardType, rewardAmount = rewardAmount, awardedUtcTicks = transaction.createdUtcTicks
            };
            transactions.Add(transaction);
            playerTrophies.Add(trophy);
            transactionIds.Add(normalizedId);
            return true;
        }

        public TournamentRewardLedgerSnapshot ExportSnapshot()
        {
            var snapshot = new TournamentRewardLedgerSnapshot();
            foreach (var item in transactions) snapshot.transactions.Add(Clone(item));
            foreach (var item in playerTrophies) snapshot.playerTrophies.Add(Clone(item));
            return snapshot;
        }

        public static TournamentRewardLedger FromSnapshot(TournamentRewardLedgerSnapshot snapshot)
        {
            if (snapshot == null) return new TournamentRewardLedger();
            if (snapshot.schemaVersion != 1) throw new ArgumentException("Unsupported reward ledger snapshot version.", nameof(snapshot));
            var ledger = new TournamentRewardLedger();
            if (snapshot.transactions != null)
            {
                foreach (var item in snapshot.transactions)
                {
                    if (item == null || string.IsNullOrWhiteSpace(item.transactionId) || item.transactionId != item.transactionId.Trim() ||
                        string.IsNullOrWhiteSpace(item.tournamentId) || item.amount < 0 ||
                        !ledger.transactionIds.Add(item.transactionId))
                        throw new ArgumentException("Reward snapshot contains an invalid or duplicate transaction.", nameof(snapshot));
                    ledger.transactions.Add(Clone(item));
                }
            }
            var trophyIds = new HashSet<string>(StringComparer.Ordinal);
            if (snapshot.playerTrophies != null)
            {
                foreach (var item in snapshot.playerTrophies)
                {
                    if (item == null || string.IsNullOrWhiteSpace(item.trophyId) || item.trophyId != item.trophyId.Trim() ||
                        string.IsNullOrWhiteSpace(item.playerId) || !trophyIds.Add(item.trophyId) ||
                        !ledger.transactionIds.Contains(item.trophyId))
                        throw new ArgumentException("Reward snapshot contains an invalid player trophy.", nameof(snapshot));
                    ledger.playerTrophies.Add(Clone(item));
                }
            }
            return ledger;
        }

        public void MergeSnapshot(TournamentRewardLedgerSnapshot snapshot)
        {
            TournamentRewardLedger incoming = FromSnapshot(snapshot);
            foreach (var transaction in incoming.transactions)
            {
                if (transactionIds.Add(transaction.transactionId))
                    transactions.Add(Clone(transaction));
            }
            foreach (var trophy in incoming.playerTrophies)
            {
                bool exists = false;
                foreach (var current in playerTrophies)
                    if (current.trophyId == trophy.trophyId) { exists = true; break; }
                if (!exists) playerTrophies.Add(Clone(trophy));
            }
        }

        private static void ValidateTransaction(string transactionId, string tournamentId, long amount)
        {
            if (string.IsNullOrWhiteSpace(transactionId)) throw new ArgumentException("Idempotency transaction ID is required.", nameof(transactionId));
            if (string.IsNullOrWhiteSpace(tournamentId)) throw new ArgumentException("Tournament ID is required.", nameof(tournamentId));
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        }

        private static TournamentRewardTransaction Clone(TournamentRewardTransaction item) => new TournamentRewardTransaction
        {
            transactionId = item.transactionId, tournamentId = item.tournamentId, seasonId = item.seasonId,
            teamId = item.teamId, playerId = item.playerId, franchiseIdAtAward = item.franchiseIdAtAward,
            rewardType = item.rewardType, amount = item.amount, createdUtcTicks = item.createdUtcTicks
        };

        private static PlayerTrophyRecord Clone(PlayerTrophyRecord item) => new PlayerTrophyRecord
        {
            trophyId = item.trophyId, tournamentId = item.tournamentId, seasonId = item.seasonId,
            playerId = item.playerId, franchiseIdAtAward = item.franchiseIdAtAward,
            awardType = item.awardType, rewardAmount = item.rewardAmount, awardedUtcTicks = item.awardedUtcTicks
        };
    }
}