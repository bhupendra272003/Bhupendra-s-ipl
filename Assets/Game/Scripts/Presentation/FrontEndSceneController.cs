using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using IPLLegends.Application;
using IPLLegends.Core;
using IPLLegends.Franchise;
using IPLLegends.Persistence;
using IPLLegends.Players;
using IPLLegends.Rules;
namespace IPLLegends.Presentation
{
    public static class FrontEndMatchSetupPolicy
    {
        public static MatchRuleset CreateRuleset(int overs)
        {
            if (overs != 5 && overs != 10 && overs != 20)
                throw new ArgumentOutOfRangeException(nameof(overs), "Choose 5, 10 or 20 overs.");
            var result = new MatchRuleset {
                rulesetId = "ipl-legends-" + overs + "over", format = (MatchFormat)overs,
                inningsOvers = overs, maxOversPerBowler = BowlingRules.GetMaxOversPerBowler(overs)
            };
            result.Validate();
            return result;
        }
    }
    /// <summary>Offline front-end navigation with explicit local player entry and career squad management.</summary>
    public sealed class FrontEndSceneController : MonoBehaviour
    {
        private const string Hub = "IPLLegends_FranchiseHub";
        private const string Teams = "IPLLegends_TeamSelection";
        private const string Setup = "IPLLegends_MatchSetup";
        private const string Preview = "IPLLegends_Match_Blockout";
        private static string selectedCareerId;
        private static int selectedOvers = 20;
        private readonly CareerSaveService saves = new CareerSaveService();
        private CareerSquadService squads;
        private List<CareerSave> careers = new List<CareerSave>();
        private CareerSave activeCareer;
        private string careerName = "My IPL Career", franchiseName = "My Franchise", shortName = "MYFC";
        private string city = "Udaipur", groundId = "home-ground", groundName = "Home Stadium";
        private string playerName = "", countryCode = "IND", countryName = "India", playerAge = "24", playerSalary = "5000000";
        private int playerRoleIndex;
        private Vector2 scroll;
        private string message = "";
        private void Start() { squads = new CareerSquadService(saves); Refresh(); activeCareer = LoadSelectedCareer(); }
        private void OnGUI()
        {
            float w = Mathf.Min(720, Screen.width - 28);
            GUILayout.BeginArea(new Rect((Screen.width-w)/2, 14, w, Screen.height-28), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Space(12);
            GUILayout.Label("IPL LEGENDS", new GUIStyle(GUI.skin.label) { fontSize=30, fontStyle=FontStyle.Bold, alignment=TextAnchor.MiddleCenter });
            GUILayout.Label("OFFLINE CRICKET FRANCHISE SIMULATOR", new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter });
            GUILayout.Space(20);
            string page = SceneManager.GetActiveScene().name;
            if (page == "IPLLegends_MainMenu") MainMenu();
            else if (page == Hub) FranchiseHub();
            else if (page == Teams) TeamSelection();
            else if (page == Setup) MatchSetup();
            else StadiumPreview();
            if (!string.IsNullOrEmpty(message)) GUILayout.Label(message, GUI.skin.box);
            GUILayout.EndScrollView(); GUILayout.EndArea();
        }
        private void MainMenu()
        {
            GUILayout.Label("YOUR FRANCHISE. YOUR LEGACY.");
            GUILayout.Label("Create a club, manage a local career and enter the stadium. No network connection required.");
            if (GUILayout.Button("CONTINUE CAREER", GUILayout.Height(52))) { Refresh(); if (careers.Count>0) selectedCareerId=careers[0].careerId; SceneNavigator.Load(Hub); }
            if (GUILayout.Button("NEW FRANCHISE", GUILayout.Height(52))) SceneNavigator.Load(Hub);
        }
        private void FranchiseHub()
        {
            GUILayout.Label("FRANCHISE HUB"); GUILayout.Label("Create a locally saved career", GUI.skin.box);
            careerName=Field("Career name",careerName); franchiseName=Field("Franchise name",franchiseName);
            shortName=Field("Short name (max 5)",shortName); city=Field("City",city);
            groundId=Field("Home ground ID",groundId); groundName=Field("Home ground name",groundName);
            if (GUILayout.Button("CREATE & SAVE FRANCHISE",GUILayout.Height(48))) CreateCareer();
            GUILayout.Space(16); GUILayout.Label("SAVED CAREERS",GUI.skin.box);
            if (careers.Count==0) GUILayout.Label("No saved careers yet.");
            foreach (var c in careers)
                if (c!=null && c.franchise!=null && c.franchise.branding!=null &&
                    GUILayout.Button(c.careerName+"  •  "+c.franchise.branding.franchiseName,GUILayout.Height(42)))
                { selectedCareerId=c.careerId; activeCareer=c; SceneNavigator.Load(Teams); }
            if (GUILayout.Button("MAIN MENU")) SceneNavigator.Load("IPLLegends_MainMenu");
        }
        private void TeamSelection()
        {
            GUILayout.Label("TEAM SELECTION");
            CareerSave c=SelectedCareer();
            if (c==null) { GUILayout.Label("Select a valid saved career first."); if(GUILayout.Button("FRANCHISE HUB")) SceneNavigator.Load(Hub); return; }
            var b=c.franchise.branding;
            GUILayout.Label("YOUR FRANCHISE",GUI.skin.box); GUILayout.Label(b.franchiseName+" ("+b.shortName+")");
            GUILayout.Label("City: "+b.city+"   |   Home: "+b.homeGroundName);
            GUILayout.Label("Career: "+c.careerName);
            RenderSquad(c);
            if(GUILayout.Button("CONTINUE TO MATCH SETUP",GUILayout.Height(50))) SceneNavigator.Load(Setup);
            if(GUILayout.Button("CHANGE CAREER")) SceneNavigator.Load(Hub);
        }
        private void RenderSquad(CareerSave career)
        {
            GUILayout.Space(10); GUILayout.Label("CAREER SQUAD  ("+(career.squad==null?0:career.squad.Count)+"/25)",GUI.skin.box);
            List<PlayerRecord> squad=squads.GetSquad(career.careerId);
            if(squad.Count==0) GUILayout.Label("No players registered. Add players using verified roster information; entries are stored locally.");
            foreach(PlayerRecord player in squad)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(player.displayName+"  •  "+player.role+"  •  "+player.countryCode);
                if(GUILayout.Button("RELEASE",GUILayout.Width(90))) { squads.ReleasePlayer(career.careerId,player.playerId); activeCareer=saves.LoadCareer(career.careerId); message="Released "+player.displayName+" from the active squad."; }
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(8); GUILayout.Label("ADD PLAYER RECORD",GUI.skin.box);
            playerName=Field("Player name",playerName); countryCode=Field("Country code (e.g. IND)",countryCode);
            countryName=Field("Country name",countryName); playerAge=Field("Age (16–50)",playerAge);
            playerSalary=Field("Contract salary (whole currency units)",playerSalary);
            string[] roles=Enum.GetNames(typeof(PlayerRole));
            playerRoleIndex=GUILayout.SelectionGrid(Mathf.Clamp(playerRoleIndex,0,roles.Length-1),roles,2);
            GUILayout.Label("Only enter player details from a roster/source you are entitled to use. The game does not prefill fictional or unverified players.");
            if(GUILayout.Button("REGISTER PLAYER TO THIS FRANCHISE",GUILayout.Height(44))) AddPlayer(career);
        }
        private void AddPlayer(CareerSave career)
        {
            int age; long salary;
            if(!int.TryParse(playerAge,out age) || !long.TryParse(playerSalary,out salary))
            { message="Enter a valid age and whole-number contract salary."; return; }
            CareerSquadResult result=squads.CreateAndRegisterPlayer(career.careerId,playerName,countryCode,countryName,age,
                (PlayerRole)playerRoleIndex,salary,1);
            if(!result.Success) { message=string.Join(" ",result.Errors); return; }
            activeCareer=saves.LoadCareer(career.careerId);
            playerName=""; message="Player registered and saved to this career.";
        }
        private void MatchSetup()
        {
            GUILayout.Label("MATCH SETUP"); CareerSave c=SelectedCareer();
            if(c==null) { GUILayout.Label("Select a saved franchise first."); if(GUILayout.Button("TEAM SELECTION")) SceneNavigator.Load(Teams); return; }
            GUILayout.Label("Home team: "+c.franchise.branding.franchiseName);
            GUILayout.Label("INNINGS FORMAT"); GUILayout.BeginHorizontal(); Format(5); Format(10); Format(20); GUILayout.EndHorizontal();
            MatchRuleset rules=FrontEndMatchSetupPolicy.CreateRuleset(selectedOvers);
            GUILayout.Label(selectedOvers+" overs per innings  •  "+rules.maxOversPerBowler+" overs maximum per bowler");
            GUILayout.Label("Quota is read from the shared BowlingRules authority.");
            GUILayout.Space(12); GUILayout.Label("ROSTER STATUS",GUI.skin.box);
            List<PlayerRecord> squad=squads.GetSquad(c.careerId);
            GUILayout.Label("Registered players: "+squad.Count+"/25. A full playing XI, opposition roster and match bootstrap are still required.");
            if(GUILayout.Button("OPEN STADIUM SCENE PREVIEW",GUILayout.Height(54))) SceneNavigator.Load(Preview);
            if(GUILayout.Button("BACK TO TEAM SELECTION")) SceneNavigator.Load(Teams);
        }
        private void StadiumPreview()
        {
            GUILayout.Label("STADIUM BLOCKOUT PREVIEW");
            GUILayout.Label("The stadium scene is loaded. Match roster wiring and playable match-session bootstrap remain pending.");
            if(GUILayout.Button("RETURN TO MATCH SETUP",GUILayout.Height(48))) SceneNavigator.Load(Setup);
            if(GUILayout.Button("MAIN MENU")) SceneNavigator.Load("IPLLegends_MainMenu");
        }
        private void Format(int value) { if(GUILayout.Button((selectedOvers==value?"✓ ":"")+value+" OVERS",GUILayout.Height(46))) selectedOvers=value; }
        private static string Field(string label,string value) { GUILayout.Label(label); return GUILayout.TextField(value??"",GUILayout.Height(34)); }
        private void CreateCareer()
        {
            try {
                var branding=new FranchiseBranding { franchiseName=franchiseName, shortName=shortName, city=city,
                    homeGroundId=groundId, homeGroundName=groundName, homeGroundCity=city };
                FranchiseRecord franchise=FranchiseService.CreateFranchise(branding,1000000000L,800000000L,100000000L,FranchiseAcquisitionType.Created);
                CareerSave career=saves.CreateCareer(careerName,GameMode.FranchiseAuction,"IPL-2026",franchise);
                selectedCareerId=career.careerId; activeCareer=career; Refresh(); SceneNavigator.Load(Teams);
            } catch(Exception ex) { message="Could not save career: "+ex.Message; }
        }
        private void Refresh() { try { careers=saves.ListCareers(); } catch(Exception ex) { message="Career save error: "+ex.Message; } if(careers==null) careers=new List<CareerSave>(); }
        private CareerSave SelectedCareer() { if(activeCareer!=null && activeCareer.careerId==selectedCareerId) return activeCareer; activeCareer=LoadSelectedCareer(); return activeCareer; }
        private CareerSave LoadSelectedCareer() { if(string.IsNullOrEmpty(selectedCareerId)) return null; try{return saves.LoadCareer(selectedCareerId);}catch(Exception ex){message=ex.Message;return null;} }
    }
}