using System;
using System.IO;
using NUnit.Framework;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;

public class CareerSaveTests
{
    private string directory;

    [SetUp]
    public void SetUp()
    {
        directory = Path.Combine(Path.GetTempPath(), "IPL_LEGENDS_TEST_" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, true);
    }

    [Test]
    public void CreatesListsLoadsAndDeletesIndependentCareerSlot()
    {
        var saves = new CareerSaveService(directory);
        var branding = new FranchiseBranding
        {
            franchiseName = "Udaipur Royals", shortName = "UDR", city = "Udaipur",
            primaryColor = "#142B52", secondaryColor = "#F5B83D",
            homeGroundId = "udaipur-arena", homeGroundName = "Udaipur Arena"
        };
        var franchise = FranchiseService.CreateFranchise(branding, 1000000, 700000, 100000);
        var created = saves.CreateCareer("My First Career", GameMode.FranchiseAuction, "IPL-CUSTOM-01", franchise);

        Assert.AreEqual(1, saves.ListCareers().Count);
        var loaded = saves.LoadCareer(created.careerId);
        Assert.AreEqual("My First Career", loaded.careerName);
        Assert.AreEqual("Udaipur Royals", loaded.franchise.branding.franchiseName);
        Assert.IsTrue(saves.DeleteCareer(created.careerId));
        Assert.IsNull(saves.LoadCareer(created.careerId));
        Assert.AreEqual(0, saves.ListCareers().Count);
    }

    [Test]
    public void RejectsInvalidCareerIdBeforeBuildingPath()
    {
        var saves = new CareerSaveService(directory);
        Assert.Throws<ArgumentException>(() => saves.LoadCareer("../../escape"));
    }
}
