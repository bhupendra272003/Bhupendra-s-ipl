using System;
using System.Collections.Generic;
using IPLLegends.Persistence;
using IPLLegends.Franchise;
using IPLLegends.Players;

namespace IPLLegends.Application
{
    public sealed class SeasonAdvanceResult
    {
        public int NewSeasonNumber { get; internal set; }
        public List<string> ExpiredPlayerContracts { get; } = new List<string>();
        public List<string> ExpiredStaffContracts { get; } = new List<string>();
    }

    /// <summary>Applies deterministic end-of-season age, contract, fitness and staff progression.</summary>
    public static class CareerSeasonProgressionService
    {
        public static SeasonAdvanceResult AdvanceSeason(CareerSave career, int expectedSeasonNumber)
        {
            if (career == null || career.franchise == null || career.franchise.finance == null)
                throw new ArgumentException("A valid career and franchise finance record are required.", nameof(career));
            if (expectedSeasonNumber < 1)
                throw new ArgumentOutOfRangeException(nameof(expectedSeasonNumber), "Expected season number must be positive.");
            if (career.currentSeasonNumber != expectedSeasonNumber)
                throw new InvalidOperationException("Season advance request is stale. Expected season " +
                    expectedSeasonNumber + " but the career is currently on season " + career.currentSeasonNumber + ".");
            if (career.currentSeasonNumber == int.MaxValue)
                throw new InvalidOperationException("Career season number cannot be advanced further.");

            career.completedMilestones = career.completedMilestones ?? new List<string>();
            string completedSeasonMarker = "season_" + expectedSeasonNumber + "_advanced";
            if (career.completedMilestones.Contains(completedSeasonMarker))
                throw new InvalidOperationException("Season " + career.currentSeasonNumber + " has already been advanced.");

            var result = new SeasonAdvanceResult { NewSeasonNumber = career.currentSeasonNumber + 1 };
            List<PlayerRecord> squad = career.squad ?? new List<PlayerRecord>();
            foreach (PlayerRecord player in squad)
            {
                if (player == null) continue;
                player.Normalize();
                player.age = Math.Min(45, player.age + 1);
                player.condition.fitness = Math.Min(100, player.condition.fitness + 20);
                player.condition.fatigue = Math.Max(0, player.condition.fatigue - 30);
                player.condition.morale = Math.Min(100, player.condition.morale + 5);
                player.condition.injuryRecoveryDays = Math.Max(0, player.condition.injuryRecoveryDays - 30);
                if (player.condition.injuryRecoveryDays == 0 &&
                    player.condition.injuryStatus != PlayerInjuryStatus.Fit)
                    player.condition.injuryStatus = PlayerInjuryStatus.Fit;
                else if (player.condition.injuryStatus == PlayerInjuryStatus.Injured)
                    player.condition.injuryStatus = PlayerInjuryStatus.Recovering;

                PlayerContract contract = player.contract;
                if (contract == null || contract.status != PlayerContractStatus.Active) continue;
                contract.seasonsRemaining = Math.Max(0, contract.seasonsRemaining - 1);
                if (contract.seasonsRemaining == 0)
                {
                    contract.status = PlayerContractStatus.Expired;
                    contract.franchiseId = string.Empty;
                    result.ExpiredPlayerContracts.Add(player.playerId);
                }
            }

            if (career.franchise.staff != null)
            {
                for (int i = career.franchise.staff.Count - 1; i >= 0; i--)
                {
                    StaffContract staff = career.franchise.staff[i];
                    if (staff == null) { career.franchise.staff.RemoveAt(i); continue; }
                    staff.seasonsRemaining = Math.Max(0, staff.seasonsRemaining - 1);
                    if (staff.seasonsRemaining > 0) continue;
                    result.ExpiredStaffContracts.Add(staff.contractId);
                    career.franchise.finance.staffSalaryCommitment =
                        Math.Max(0, career.franchise.finance.staffSalaryCommitment - staff.annualSalary);
                    career.franchise.finance.remainingBudget =
                        checked(career.franchise.finance.remainingBudget + staff.annualSalary);
                    career.franchise.staff.RemoveAt(i);
                }
            }

            career.currentSeasonNumber = result.NewSeasonNumber;
            career.franchise.seasonsOwned = Math.Max(0, career.franchise.seasonsOwned) + 1;
            career.completedMilestones.Add(completedSeasonMarker);
            string milestone = "season_" + result.NewSeasonNumber + "_started";
            if (!career.completedMilestones.Contains(milestone))
                career.completedMilestones.Add(milestone);
            return result;
        }
    }
}
