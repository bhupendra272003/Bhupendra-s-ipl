using System;
using System.Collections.Generic;
using IPLLegends.Persistence;
namespace IPLLegends.Players
{
    public sealed class CareerSquadResult
    {
        public bool Success { get; internal set; }
        public IReadOnlyList<string> Errors => errors;
        private readonly List<string> errors = new List<string>();
        internal void AddError(string error) { errors.Add(error); }
    }
    /// <summary>Career-local squad registration. Requires real PlayerRecord data and an active matching franchise contract.</summary>
    public sealed class CareerSquadService
    {
        public const int DefaultMaximumSquadSize = 25;
        public const int DefaultMaximumOverseasPlayers = 8;
        private readonly CareerSaveService saves;
        private readonly int maximumSquadSize;
        private readonly int maximumOverseasPlayers;
        public CareerSquadService(CareerSaveService saves,
            int maximumSquadSize = DefaultMaximumSquadSize,
            int maximumOverseasPlayers = DefaultMaximumOverseasPlayers)
        {
            this.saves = saves ?? throw new ArgumentNullException(nameof(saves));
            if (maximumSquadSize < 1) throw new ArgumentOutOfRangeException(nameof(maximumSquadSize));
            if (maximumOverseasPlayers < 0) throw new ArgumentOutOfRangeException(nameof(maximumOverseasPlayers));
            this.maximumSquadSize = maximumSquadSize;
            this.maximumOverseasPlayers = maximumOverseasPlayers;
        }
        public List<PlayerRecord> GetSquad(string careerId)
        {
            CareerSave career = RequireCareer(careerId);
            return new List<PlayerRecord>(career.squad);
        }
        public CareerSquadResult RegisterPlayer(string careerId, PlayerRecord player)
        {
            var result = new CareerSquadResult();
            CareerSave career = RequireCareer(careerId);
            if (player == null) { result.AddError("Player record is required."); return result; }
            player.Normalize();
            if (player.contract == null || !player.contract.IsActive ||
                !string.Equals(player.contract.franchiseId, career.franchise.franchiseId, StringComparison.Ordinal))
            {
                result.AddError("Player must have an active contract with this career's franchise.");
                return result;
            }
            var candidate = new List<PlayerRecord>(career.squad);
            candidate.Add(player);
            PlayerRegistrationResult validation = PlayerRegistrationValidator.Validate(
                candidate, maximumSquadSize, maximumOverseasPlayers);
            if (!validation.IsValid)
            {
                foreach (string error in validation.Errors) result.AddError(error);
                return result;
            }
            career.squad = candidate;
            saves.SaveCareer(career);
            result.Success = true;
            return result;
        }
        public bool ReleasePlayer(string careerId, string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId)) throw new ArgumentException("Player ID is required.", nameof(playerId));
            CareerSave career = RequireCareer(careerId);
            PlayerRecord player = career.squad.Find(x => x != null && string.Equals(x.playerId, playerId, StringComparison.Ordinal));
            if (player == null) return false;
            if (player.contract != null)
            {
                player.contract.status = PlayerContractStatus.Released;
                player.contract.franchiseId = string.Empty;
            }
            career.squad.Remove(player);
            saves.SaveCareer(career);
            return true;
        }
        private CareerSave RequireCareer(string careerId)
        {
            CareerSave career = saves.LoadCareer(careerId);
            if (career == null) throw new InvalidOperationException("The requested career does not exist.");
            if (career.franchise == null || string.IsNullOrWhiteSpace(career.franchise.franchiseId))
                throw new InvalidOperationException("The career has no valid franchise identity.");
            if (career.squad == null) career.squad = new List<PlayerRecord>();
            return career;
        }
    }
}