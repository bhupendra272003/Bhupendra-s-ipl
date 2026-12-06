using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Rules;
namespace IPLLegends.Tests
{
 public sealed class PlayerPerformanceLedgerTests
 {
  private static DeliveryOutcome Ball(string striker,string bowler,int runs=0,ExtraType extra=ExtraType.None)
   =>new DeliveryOutcome{strikerId=striker,bowlerId=bowler,batterRuns=runs,extraType=extra};
  [Test] public void OrangeAndPurpleCapsAggregateFromOutcomes()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterDelivery(Ball("a","x",4),"home","away");l.RegisterDelivery(Ball("a","x",6),"home","away");
   l.RegisterDelivery(new DeliveryOutcome{strikerId="b",bowlerId="x",isWicket=true,wicketKind=WicketKind.Bowled,dismissedPlayerId="b"},"home","away");
   Assert.AreEqual("a",l.GetLeaderboard(PerformanceCategory.OrangeCap)[0].performance.playerId);
   Assert.AreEqual("x",l.GetLeaderboard(PerformanceCategory.PurpleCap)[0].performance.playerId);
   Assert.AreEqual(10,l.GetLeaderboard(PerformanceCategory.OrangeCap)[0].performance.runs);
  }
  [Test] public void BoundariesAndStrikeRateUseBallsFaced()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterDelivery(Ball("a","x",4),"home","away");l.RegisterDelivery(Ball("a","x",6),"home","away");
   l.RegisterDelivery(Ball("a","x",0,ExtraType.Wide),"home","away");
   var p=l.GetLeaderboard(PerformanceCategory.MostFours)[0].performance;
   Assert.AreEqual(1,p.fours);Assert.AreEqual(1,p.sixes);Assert.AreEqual(2,p.ballsFaced);Assert.AreEqual(500f,p.StrikeRate,0.01f);
  }
  [Test] public void FieldingCreditsGoToNamedFielder()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterDelivery(new DeliveryOutcome{strikerId="a",bowlerId="x",isWicket=true,wicketKind=WicketKind.Caught,dismissedPlayerId="a",fielderId="f"},"home","away");
   Assert.AreEqual(1,l.GetLeaderboard(PerformanceCategory.TopFielder)[0].performance.catches);
  }
  [Test] public void TeamFilterRestrictsLeaderboard()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterDelivery(Ball("a","x",6),"home","away");l.RegisterDelivery(Ball("b","y",4),"other","opponent");
   Assert.AreEqual("a",l.GetLeaderboard(PerformanceCategory.OrangeCap,"home")[0].performance.playerId);
  }
  [Test] public void TournamentRankingCombinesPlayerAcrossTeamRecords()
  {
   var l=new PlayerPerformanceLedger();
   l.BeginMatch("m1");l.RegisterDelivery(Ball("traveller","x",20),"team-a","team-b");
   l.BeginMatch("m2");l.RegisterDelivery(Ball("traveller","y",30),"team-c","team-d");
   var all=l.GetLeaderboard(PerformanceCategory.OrangeCap);
   Assert.AreEqual(1,all.Count);Assert.AreEqual(50,all[0].performance.runs);
   Assert.AreEqual(1,l.GetLeaderboard(PerformanceCategory.OrangeCap,"team-a").Count);
  }
  [Test] public void NonStrikerRunOutCountsAsDismissal()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterBatterParticipation("striker","home");l.RegisterBatterParticipation("runner","home");
   l.RegisterDelivery(new DeliveryOutcome{strikerId="striker",bowlerId="bowler",isWicket=true,
    wicketKind=WicketKind.RunOut,dismissedPlayerId="runner",fielderId="fielder"},"home","away");
   l.EndInnings("striker","runner");
   PlayerPerformanceRecord runner=null;
   foreach(var player in l.Players) if(player.playerId=="runner") runner=player;
   Assert.IsNotNull(runner);Assert.AreEqual(1,runner.dismissals);Assert.AreEqual(0,runner.notOuts);
   Assert.AreEqual(1,l.GetPlayerMatchHistory("runner").Count);
  }
  [Test] public void NoBallByesRecordNoBallAndOnlyPenaltyAsBowlerRuns()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterDelivery(new DeliveryOutcome{strikerId="a",bowlerId="x",extraType=ExtraType.Bye,extraRuns=2,isNoBall=true},"home","away");
   var bowler=l.GetLeaderboard(PerformanceCategory.TopFielder);
   PlayerPerformanceRecord row=null;
   foreach(var p in l.Players) if(p.playerId=="x") row=p;
   Assert.IsNotNull(row);Assert.AreEqual(1,row.noBalls);Assert.AreEqual(1,row.runsConceded);
   Assert.AreEqual(0,row.legalBallsBowled);
  }
  [Test] public void EconomyQualificationExcludesSmallSamples()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");l.RegisterDelivery(Ball("a","x",1),"home","away");
   Assert.IsEmpty(l.GetLeaderboard(PerformanceCategory.BestEconomy));
   Assert.IsNotEmpty(l.GetLeaderboard(PerformanceCategory.BestEconomy,null,10,1));
  }
 }
}