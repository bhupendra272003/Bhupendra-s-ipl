using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace IPLLegends.Franchise
{
    /// <summary>Validates and applies franchise setup and staff-contract transactions.</summary>
    public static class FranchiseService
    {
        private static readonly Regex HexColor = new Regex("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

        public static FranchiseRecord CreateFranchise(
            FranchiseBranding branding,
            long startingBudget,
            long playerPurse,
            long operationsReserve,
            FranchiseAcquisitionType acquisitionType = FranchiseAcquisitionType.Created)
        {
            ValidateBranding(branding);
            if (startingBudget <= 0) throw new ArgumentOutOfRangeException(nameof(startingBudget));
            if (playerPurse < 0 || operationsReserve < 0) throw new ArgumentOutOfRangeException("Budget allocations cannot be negative.");
            if (playerPurse > startingBudget || operationsReserve > startingBudget - playerPurse)
                throw new ArgumentException("Player purse and operations reserve cannot exceed the starting budget.");
            return FranchiseRecord.Create(branding, FranchiseFinance.Create(startingBudget, playerPurse, operationsReserve), acquisitionType);
        }

        public static void ValidateBranding(FranchiseBranding branding)
        {
            if (branding == null) throw new ArgumentNullException(nameof(branding));
            branding.NormalizeHomeGrounds();
            RequireText(branding.franchiseName, "Franchise name");
            RequireText(branding.shortName, "Short name");
            RequireText(branding.city, "City");
            RequireText(branding.homeGroundId, "Home ground");
            RequireText(branding.homeGroundName, "Home ground name");
            if (branding.shortName.Trim().Length > 5) throw new ArgumentException("Short name must be 5 characters or fewer.");
            if (!HexColor.IsMatch(branding.primaryColor ?? string.Empty)) throw new ArgumentException("Primary color must be a #RRGGBB hex value.");
            if (!HexColor.IsMatch(branding.secondaryColor ?? string.Empty)) throw new ArgumentException("Secondary color must be a #RRGGBB hex value.");
        }

        public static void HireStaff(FranchiseRecord franchise, StaffContract contract)
        {
            if (franchise == null) throw new ArgumentNullException(nameof(franchise));
            if (contract == null) throw new ArgumentNullException(nameof(contract));
            if (franchise.finance == null) throw new InvalidOperationException("Franchise finance is missing.");
            RequireText(contract.contractId, "Contract ID");
            RequireText(contract.displayName, "Staff member name");
            if (contract.annualSalary <= 0) throw new ArgumentOutOfRangeException(nameof(contract.annualSalary));
            if (contract.seasonsRemaining <= 0) throw new ArgumentOutOfRangeException(nameof(contract.seasonsRemaining));
            if (franchise.staff == null) franchise.staff = new List<StaffContract>();
            if (franchise.staff.Exists(x => x != null && x.role == contract.role))
                throw new InvalidOperationException("A staff member is already assigned to this role.");
            if (contract.annualSalary > franchise.finance.remainingBudget)
                throw new InvalidOperationException("Insufficient franchise budget for this contract.");

            // Commit only after all checks pass.
            franchise.finance.remainingBudget -= contract.annualSalary;
            franchise.finance.staffSalaryCommitment += contract.annualSalary;
            franchise.staff.Add(contract);
        }

        public static void ReleaseStaff(FranchiseRecord franchise, string contractId)
        {
            if (franchise == null) throw new ArgumentNullException(nameof(franchise));
            if (franchise.finance == null) throw new InvalidOperationException("Franchise finance is missing.");
            if (string.IsNullOrWhiteSpace(contractId)) throw new ArgumentException("Contract ID is required.", nameof(contractId));
            if (franchise.staff == null) return;
            var contract = franchise.staff.Find(x => x != null && x.contractId == contractId);
            if (contract == null) return;
            franchise.staff.Remove(contract);
            franchise.finance.staffSalaryCommitment = Math.Max(0, franchise.finance.staffSalaryCommitment - contract.annualSalary);
            franchise.finance.remainingBudget += contract.annualSalary;
        }

        private static void RequireText(string value, string label)
        {
            if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException(label + " is required.");
        }
    }
}
