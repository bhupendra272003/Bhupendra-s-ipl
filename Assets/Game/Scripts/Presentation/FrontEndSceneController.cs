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

    /// <summary>Stable labels and descriptions for the two offline game modes.</summary>
    public static class FrontEndGameModePolicy
    {
        public static string GetTitle(GameMode mode)
        {
            return mode == GameMode.FranchiseAuction
                ? "FRANCHISE OWNER / PLAYER AUCTION"
                : "DIRECT TOURNAMENT";
        }

        public static string GetDescription(GameMode mode)
        {
            return mode == GameMode.FranchiseAuction
                ? "Build your franchise, manage its purse and assemble a squad through player signings."
                : "Skip the auction and enter tournament play with a manually assembled team.";
        }
    }

    /// <summary>Single source for the user-facing BCR GROUP brand identity.</summary>
    public static class FrontEndBrandingIdentity
    {
        public const string GameTitle = "BHUPENDRA IPL LEGENDS";
        public const string CompanyName = "BCR GROUP";
        public const string Tagline = "A Cricket Franchise Experience";
        public const string LogoResourceName = "BCRGroupLogo";

        public static Texture2D LoadOfficialLogo()
        {
            return Resources.Load<Texture2D>(LogoResourceName);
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
        private static GameMode selectedGameMode = GameMode.FranchiseAuction;
        private bool showModeSelection;
        private string opponentCareerId = "";
        private bool homeBatsFirst = true;
        private readonly CareerSaveService saves = new CareerSaveService();
        private CareerSquadService squads;
        private PlayingXISelectionService playingXI;
        private readonly List<string> selectedXiIds = new List<string>();
        private string xiCareerId = "";
        private string captainId = "", wicketKeeperId = "", openingStrikerId = "", openingNonStrikerId = "", openingBowlerId = "";
        private List<CareerSave> careers = new List<CareerSave>();
        private CareerSave activeCareer;
        private string careerName = "My IPL Career", franchiseName = "My Franchise", shortName = "MYFC";
        private string city = "Udaipur", groundId = "home-ground", groundName = "Home Stadium";
        private string playerName = "", countryCode = "IND", countryName = "India", playerAge = "24", playerSalary = "5000000";
        private int playerRoleIndex;
        private Vector2 scroll;
        private string message = "";
        private Texture2D officialLogo;

        private void Start()
        {
            officialLogo = FrontEndBrandingIdentity.LoadOfficialLogo();
            if (officialLogo == null)
                Debug.LogError("Official BCRGroupLogo resource is missing from the front-end.", this);
            squads = new CareerSquadService(saves);
            playingXI = new PlayingXISelectionService(saves);
            Refresh();
            activeCareer = LoadSelectedCareer();
        }
        private void OnGUI()
        {
            float w = Mathf.Min(720, Screen.width - 28);
            GUILayout.BeginArea(new Rect((Screen.width-w)/2, 14, w, Screen.height-28), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            Rect logoRect = GUILayoutUtility.GetRect(112f, 112f, GUILayout.ExpandWidth(false));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            if (officialLogo != null)
                GUI.DrawTexture(logoRect, officialLogo, ScaleMode.ScaleToFit, true);
            GUILayout.Label(FrontEndBrandingIdentity.GameTitle,
                new GUIStyle(GUI.skin.label) { fontSize=30, fontStyle=FontStyle.Bold, alignment=TextAnchor.MiddleCenter });
            GUILayout.Label(FrontEndBrandingIdentity.CompanyName,
                new GUIStyle(GUI.skin.label) { fontStyle=FontStyle.Bold, alignment=TextAnchor.MiddleCenter });
            GUILayout.Label(FrontEndBrandingIdentity.Tagline,
                new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter });
            GUILayout.Label("OFFLINE CRICKET FRANCHISE SIMULATOR",
                new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter });
            GUILayout.Space(12);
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
            if (GUILayout.Button("CONTINUE CAREER", GUILayout.Height(52)))
            {
                Refresh();
                if (careers.Count > 0)
                {
                    selectedCareerId = careers[0].careerId;
                    selectedGameMode = careers[0].gameMode;
                    SceneNavigator.Load(Teams);
                }
                else
                {
                    message = "No saved career found. Choose a game mode to start.";
                    showModeSelection = true;
                }
            }
            if (GUILayout.Button(showModeSelection ? "HIDE GAME MODES" : "NEW GAME", GUILayout.Height(52)))
                showModeSelection = !showModeSelection;
            if (showModeSelection) ModeSelection();
        }
        private void ModeSelection()
        {
            GUILayout.Space(12);
            GUILayout.Label("CHOOSE YOUR GAME MODE", GUI.skin.box);
            GUILayout.Label("Both modes are designed for offline play.");
            if (GUILayout.Button("FRANCHISE OWNER / PLAYER AUCTION", GUILayout.Height(58)))
            {
                selectedGameMode = GameMode.FranchiseAuction;
                SceneNavigator.Load(Hub);
            }
            GUILayout.Label(FrontEndGameModePolicy.GetDescription(GameMode.FranchiseAuction));
            GUILayout.Space(8);
            if (GUILayout.Button("DIRECT TOURNAMENT — NO AUCTION", GUILayout.Height(58)))
            {
                selectedGameMode = GameMode.DirectTournament;
                SceneNavigator.Load(Hub);
            }
            GUILayout.Label(FrontEndGameModePolicy.GetDescription(GameMode.DirectTournament));
        }

        private void FranchiseHub()
        {
            GUILayout.Label(FrontEndGameModePolicy.GetTitle(selectedGameMode), GUI.skin.box);
            GUILayout.Label(FrontEndGameModePolicy.GetDescription(selectedGameMode));
            GUILayout.Label("Create a locally saved game", GUI.skin.box);
            careerName=Field("Career name",careerName); franchiseName=Field("Franchise name",franchiseName);
            shortName=Field("Short name (max 5)",shortName); city=Field("City",city);
            groundId=Field("Home ground ID",groundId); groundName=Field("Home ground name",groundName);
            if (GUILayout.Button("CREATE & SAVE FRANCHISE",GUILayout.Height(48))) CreateCareer();
            GUILayout.Space(16); GUILayout.Label("SAVED CAREERS",GUI.skin.box);
            if (careers.Count==0) GUILayout.Label("No saved careers yet.");
            foreach (var c in careers)
                if (c!=null && c.franchise!=null && c.franchise.branding!=null &&
                    GUILayout.Button(c.careerName+"  •  "+c.franchise.branding.franchiseName,GUILayout.Height(42)))
                { selectedCareerId=c.careerId; selectedGameMode=c.gameMode; activeCareer=c; SceneNavigator.Load(Teams); }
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
            RenderPlayingXI(c);
            if(GUILayout.Button("CONTINUE TO MATCH SETUP",GUILayout.Height(50)))
            {
                CareerSave latest = saves.LoadCareer(c.careerId);
                PlayingXIValidationResult xi = latest == null
                    ? new PlayingXIValidationResult()
                    : PlayingXISelectionPolicy.Validate(latest, latest.playingXI);
                if (xi.IsValid) SceneNavigator.Load(Setup);
                else message = "Save a valid Playing XI before continuing: " + string.Join(" ", xi.Errors);
            }
            if(GUILayout.Button("CHANGE CAREER")) SceneNavigator.Load(Hub);
        }
        private void RenderPlayingXI(CareerSave career)
        {
            if (career == null) return;
            if (!string.Equals(xiCareerId, career.careerId, StringComparison.Ordinal))
            {
                xiCareerId = career.careerId;
                selectedXiIds.Clear();
                captainId = wicketKeeperId = openingStrikerId = openingNonStrikerId = openingBowlerId = "";
                PlayingXISelection saved = playingXI.Load(career.careerId);
                if (saved != null)
                {
                    selectedXiIds.AddRange(saved.playerIds);
                    captainId = saved.captainId;
                    wicketKeeperId = saved.wicketKeeperId;
                    openingStrikerId = saved.openingStrikerId;
                    openingNonStrikerId = saved.openingNonStrikerId;
                    openingBowlerId = saved.openingBowlerId;
                }
            }

            List<PlayerRecord> squad = squads.GetSquad(career.careerId);
            selectedXiIds.RemoveAll(id => squad.Find(p => p != null && p.playerId == id) == null);
            ClearInvalidAssignments();
            GUILayout.Space(14);
            GUILayout.Label("PLAYING XI SELECTION", GUI.skin.box);
            GUILayout.Label("Choose exactly 11 contracted players. The four-overseas-player limit is checked when saving.");
            if (squad.Count == 0)
                GUILayout.Label("Register players above before selecting your Playing XI.");

            int selectedCount = 0;
            for (int i = 0; i < squad.Count; i++)
            {
                PlayerRecord player = squad[i];
                bool selected = selectedXiIds.Contains(player.playerId);
                bool next = GUILayout.Toggle(selected,
                    player.displayName + "  •  " + player.role + "  •  " + player.countryCode +
                    (player.condition != null && player.condition.injuryStatus == PlayerInjuryStatus.Injured ? "  •  INJURED" : ""));
                if (next && !selected)
                {
                    if (selectedXiIds.Count < PlayingXISelectionPolicy.RequiredPlayers)
                        selectedXiIds.Add(player.playerId);
                    else
                        message = "The Playing XI can contain only 11 players.";
                }
                else if (!next && selected)
                {
                    selectedXiIds.Remove(player.playerId);
                    ClearInvalidAssignments();
                }
            }
            selectedCount = selectedXiIds.Count;
            GUILayout.Label("Selected: " + selectedCount + "/11", GUI.skin.box);

            List<PlayerRecord> chosen = new List<PlayerRecord>();
            foreach (PlayerRecord player in squad)
                if (selectedXiIds.Contains(player.playerId)) chosen.Add(player);
            if (chosen.Count > 0)
            {
                captainId = AssignmentField("Captain", chosen, captainId, false);
                wicketKeeperId = AssignmentField("Wicketkeeper", chosen, wicketKeeperId, false);
                openingStrikerId = AssignmentField("Opening striker", chosen, openingStrikerId, false);
                openingNonStrikerId = AssignmentField("Opening non-striker", chosen, openingNonStrikerId, false);
                openingBowlerId = AssignmentField("Opening bowler", chosen, openingBowlerId, true);
            }
            else
            {
                GUILayout.Label("Select players to assign match roles.");
            }

            if (GUILayout.Button("VALIDATE & SAVE PLAYING XI", GUILayout.Height(48)))
            {
                var selection = new PlayingXISelection
                {
                    playerIds = new List<string>(selectedXiIds),
                    captainId = captainId,
                    wicketKeeperId = wicketKeeperId,
                    openingStrikerId = openingStrikerId,
                    openingNonStrikerId = openingNonStrikerId,
                    openingBowlerId = openingBowlerId
                };
                PlayingXIValidationResult result = playingXI.Save(career.careerId, selection);
                message = result.IsValid
                    ? "Playing XI validated and saved successfully."
                    : "Playing XI validation: " + string.Join(" ", result.Errors);
                if (result.IsValid) activeCareer = saves.LoadCareer(career.careerId);
            }
            if (career.playingXI != null && selectedCount == 11)
                GUILayout.Label("A saved Playing XI is available for this career.");
        }

        private string AssignmentField(string label, List<PlayerRecord> players, string currentId, bool bowlingOnly)
        {
            List<PlayerRecord> options = new List<PlayerRecord>();
            foreach (PlayerRecord player in players)
                if (!bowlingOnly || PlayingXISelectionPolicy.CanBowl(player)) options.Add(player);
            GUILayout.Label(label);
            if (options.Count == 0)
            {
                GUILayout.Label(bowlingOnly ? "No available bowling-capable player selected." : "No selected players available.");
                return "";
            }
            string[] labels = new string[options.Count + 1];
            labels[0] = "Unassigned";
            int selectedIndex = 0;
            for (int i = 0; i < options.Count; i++)
            {
                labels[i + 1] = options[i].displayName;
                if (options[i].playerId == currentId) selectedIndex = i + 1;
            }
            int nextIndex = GUILayout.SelectionGrid(selectedIndex, labels, 2);
            return nextIndex > 0 && nextIndex <= options.Count ? options[nextIndex - 1].playerId : "";
        }

        private void ClearInvalidAssignments()
        {
            if (!selectedXiIds.Contains(captainId)) captainId = "";
            if (!selectedXiIds.Contains(wicketKeeperId)) wicketKeeperId = "";
            if (!selectedXiIds.Contains(openingStrikerId)) openingStrikerId = "";
            if (!selectedXiIds.Contains(openingNonStrikerId)) openingNonStrikerId = "";
            if (!selectedXiIds.Contains(openingBowlerId)) openingBowlerId = "";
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
            Refresh();
            GUILayout.Label("MATCH SETUP");
            CareerSave home = SelectedCareer();
            if (home == null)
            {
                GUILayout.Label("Select a saved franchise first.");
                if (GUILayout.Button("TEAM SELECTION")) SceneNavigator.Load(Teams);
                return;
            }
            GUILayout.Label("HOME TEAM: " + home.franchise.branding.franchiseName);
            GUILayout.Label("INNINGS FORMAT");
            GUILayout.BeginHorizontal(); Format(5); Format(10); Format(20); GUILayout.EndHorizontal();
            MatchRuleset rules = FrontEndMatchSetupPolicy.CreateRuleset(selectedOvers);
            GUILayout.Label(selectedOvers + " overs per innings  •  " + rules.maxOversPerBowler +
                " overs maximum per bowler");
            GUILayout.Label("Bowling quota: 5 overs = 1, 10 overs = 2, 20 overs = 4 per bowler.");
            GUILayout.Label("TOSS / BATTING ORDER", GUI.skin.box);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button((homeBatsFirst ? "✓ " : "") + "HOME BATS FIRST", GUILayout.Height(42)))
                homeBatsFirst = true;
            if (GUILayout.Button((!homeBatsFirst ? "✓ " : "") + "OPPONENT BATS FIRST", GUILayout.Height(42)))
                homeBatsFirst = false;
            GUILayout.EndHorizontal();

            GUILayout.Space(12);
            GUILayout.Label("SELECT LOCAL OPPONENT", GUI.skin.box);
            int eligibleOpponents = 0;
            foreach (CareerSave candidate in careers)
            {
                if (candidate == null || candidate.franchise == null ||
                    candidate.careerId == home.careerId ||
                    candidate.franchise.franchiseId == home.franchise.franchiseId)
                    continue;
                PlayingXIValidationResult validation =
                    PlayingXISelectionPolicy.Validate(candidate, candidate.playingXI);
                if (!validation.IsValid) continue;
                eligibleOpponents++;
                bool selected = opponentCareerId == candidate.careerId;
                if (GUILayout.Button((selected ? "✓ " : "") +
                    candidate.franchise.branding.franchiseName + "  •  " + candidate.careerName,
                    GUILayout.Height(42)))
                    opponentCareerId = candidate.careerId;
            }
            if (eligibleOpponents == 0)
                GUILayout.Label("No opponent career has a valid saved Playing XI yet. Create another local franchise and register its squad.");

            CareerSave opponent = careers.Find(x => x != null && x.careerId == opponentCareerId);
            if (opponent != null)
            {
                GUILayout.Label("OPPONENT: " + opponent.franchise.branding.franchiseName, GUI.skin.box);
                GUILayout.Label("Both teams must have 11 valid contracted players and all five starting roles assigned.");
            }
            else
            {
                GUILayout.Label("Choose a second saved career with a valid Playing XI.");
            }

            MatchBootstrapResult preview = opponent == null
                ? null : MatchBootstrapService.Create(home, opponent, selectedOvers, homeBatsFirst);
            if (preview != null && !preview.IsValid)
                GUILayout.Label(string.Join(" ", preview.Errors), GUI.skin.box);

            if (GUILayout.Button("VALIDATE TEAMS & START OFFLINE MATCH", GUILayout.Height(54)))
            {
                MatchBootstrapResult result = MatchBootstrapService.Create(home, opponent, selectedOvers, homeBatsFirst);
                if (!result.IsValid)
                {
                    message = string.Join(" ", result.Errors);
                    return;
                }
                MatchBootstrapContext.Set(result.Data);
                SceneNavigator.Load(Preview);
            }
            if (GUILayout.Button("BACK TO TEAM SELECTION")) SceneNavigator.Load(Teams);
        }
        private void StadiumPreview()
        {
            GUILayout.Label("STADIUM / OFFLINE MATCH");
            MatchBootstrapData data = MatchBootstrapContext.Current;
            GUILayout.Label(data == null
                ? "No validated match setup is loaded. Return to Match Setup and select two valid teams."
                : data.firstBattingTeamName + " vs " + data.secondBattingTeamName +
                  "  •  " + data.oversPerInnings + " overs per innings");
            GUILayout.Label("The scene bridge initializes the coordinator from both saved Playing XIs.");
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
                CareerSave career=saves.CreateCareer(careerName,selectedGameMode,"IPL-2026",franchise);
                selectedCareerId=career.careerId; activeCareer=career; Refresh(); SceneNavigator.Load(Teams);
            } catch(Exception ex) { message="Could not save career: "+ex.Message; }
        }
        private void Refresh() { try { careers=saves.ListCareers(); } catch(Exception ex) { message="Career save error: "+ex.Message; } if(careers==null) careers=new List<CareerSave>(); }
        private CareerSave SelectedCareer() { if(activeCareer!=null && activeCareer.careerId==selectedCareerId) return activeCareer; activeCareer=LoadSelectedCareer(); return activeCareer; }
        private CareerSave LoadSelectedCareer() { if(string.IsNullOrEmpty(selectedCareerId)) return null; try{return saves.LoadCareer(selectedCareerId);}catch(Exception ex){message=ex.Message;return null;} }
    }
}