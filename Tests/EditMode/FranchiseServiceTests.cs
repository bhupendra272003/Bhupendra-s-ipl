using NUnit.Framework;
using IPLLegends.Franchise;

public class FranchiseServiceTests
{
    private static FranchiseBranding ValidBranding()
    {
        return new FranchiseBranding
        {
            franchiseName = "Udaipur Royals",
            shortName = "UDR",
            city = "Udaipur",
            primaryColor = "#142B52",
            secondaryColor = "#F5B83D",
            homeGroundId = "udaipur-arena",
            homeGroundName = "Udaipur Arena",
            homeGroundCity = "Udaipur"
        };
    }

    [Test]
    public void MultipleHomeGroundsNormalizeLegacyPrimaryGround()
    {
        var branding = ValidBranding();
        branding.homeGroundId = null;
        branding.homeGroundIds.Add("jaipur");
        branding.homeGroundIds.Add("guwahati");
        var franchise = FranchiseService.CreateFranchise(branding, 1000, 500, 100);
        Assert.AreEqual("jaipur", franchise.branding.homeGroundId);
        Assert.AreEqual(2, franchise.branding.homeGroundIds.Count);
        Assert.AreEqual("guwahati", franchise.branding.homeGroundIds[1]);
    }

    [Test]
    public void LegacySingleHomeGroundIsCopiedIntoMultipleGroundList()
    {
        var branding = ValidBranding();
        var franchise = FranchiseService.CreateFranchise(branding, 1000, 500, 100);
        Assert.AreEqual(1, franchise.branding.homeGroundIds.Count);
        Assert.AreEqual("udaipur-arena", franchise.branding.homeGroundIds[0]);
    }

    [Test]
    public void CreatesFranchiseWithNonOverlappingBudgetAllocations()
    {
        var franchise = FranchiseService.CreateFranchise(ValidBranding(), 100000000, 80000000, 10000000);
        Assert.AreEqual(100000000, franchise.finance.startingBudget);
        Assert.AreEqual(10000000, franchise.finance.remainingBudget);
        Assert.AreEqual(80000000, franchise.finance.playerPurse);
        Assert.AreEqual(10000000, franchise.finance.operationsReserve);
        Assert.AreEqual(0, franchise.finance.staffSalaryCommitment);
    }

    [Test]
    public void RejectsBudgetAllocationsAboveStartingBudget()
    {
        Assert.Throws<System.ArgumentException>(() =>
            FranchiseService.CreateFranchise(ValidBranding(), 100, 80, 30));
    }

    [Test]
    public void RejectsInvalidBrandColor()
    {
        var branding = ValidBranding();
        branding.primaryColor = "navy";
        Assert.Throws<System.ArgumentException>(() =>
            FranchiseService.CreateFranchise(branding, 1000, 500, 100));
    }

    [Test]
    public void HiringStaffDebitsAvailableOperatingBudget()
    {
        var franchise = FranchiseService.CreateFranchise(ValidBranding(), 100000, 50000, 10000);
        var contract = StaffContract.Create(StaffRole.HeadCoach, "Coach One", 12000, 2);
        FranchiseService.HireStaff(franchise, contract);
        Assert.AreEqual(28000, franchise.finance.remainingBudget);
        Assert.AreEqual(12000, franchise.finance.staffSalaryCommitment);
        Assert.AreEqual(1, franchise.staff.Count);
    }

    [Test]
    public void FailedHireDoesNotMutateFinance()
    {
        var franchise = FranchiseService.CreateFranchise(ValidBranding(), 100000, 50000, 10000);
        var contract = StaffContract.Create(StaffRole.HeadCoach, "Coach One", 120000, 2);
        Assert.Throws<System.InvalidOperationException>(() => FranchiseService.HireStaff(franchise, contract));
        Assert.AreEqual(40000, franchise.finance.remainingBudget);
        Assert.AreEqual(0, franchise.staff.Count);
    }

    [Test]
    public void CannotHireTwoPeopleIntoUniqueRole()
    {
        var franchise = FranchiseService.CreateFranchise(ValidBranding(), 100000, 50000, 10000);
        FranchiseService.HireStaff(franchise, StaffContract.Create(StaffRole.HeadCoach, "Coach One", 1000, 1));
        Assert.Throws<System.InvalidOperationException>(() =>
            FranchiseService.HireStaff(franchise, StaffContract.Create(StaffRole.HeadCoach, "Coach Two", 1000, 1)));
    }

    [Test]
    public void ReleasingStaffReturnsCommittedSalary()
    {
        var franchise = FranchiseService.CreateFranchise(ValidBranding(), 100000, 50000, 10000);
        var contract = StaffContract.Create(StaffRole.Analyst, "Analyst One", 1000, 1);
        FranchiseService.HireStaff(franchise, contract);
        FranchiseService.ReleaseStaff(franchise, contract.contractId);
        Assert.AreEqual(40000, franchise.finance.remainingBudget);
        Assert.AreEqual(0, franchise.finance.staffSalaryCommitment);
        Assert.AreEqual(0, franchise.staff.Count);
    }
}
