using System;
using System.Collections.Generic;
using IPLLegends.Players;
using IPLLegends.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Inspector-wired innings-break and result panel. The caller supplies the two authoritative
    /// team rosters; this component never invents player IDs or silently substitutes players.
    /// </summary>
    public sealed class M37InningsBreakAndResultPanel : MonoBehaviour
    {
        [Header("Innings break")]
        [SerializeField] private GameObject inningsBreakRoot;
        [SerializeField] private Text firstInningsScoreText;
        [SerializeField] private Text targetText;
        [SerializeField] private Dropdown strikerDropdown;
        [SerializeField] private Dropdown nonStrikerDropdown;
        [SerializeField] private Dropdown openingBowlerDropdown;
        [SerializeField] private Button startChaseButton;
        [SerializeField] private Text inningsBreakStatusText;

        [Header("Match result")]
        [SerializeField] private GameObject matchResultRoot;
        [SerializeField] private Text resultSummaryText;
        [SerializeField] private Text firstInningsResultText;
        [SerializeField] private Text secondInningsResultText;

        private MatchFlowCoordinator coordinator;
        private readonly List<PlayerRecord> battingOptions = new List<PlayerRecord>();
        private readonly List<PlayerRecord> bowlingOptions = new List<PlayerRecord>();
        private bool configured;
        private bool listenersBound;
        private bool resultFinalized;

        public bool IsConfigured => configured;

        private void Awake()
        {
            BindListeners();
            SetActive(inningsBreakRoot, false);
            SetActive(matchResultRoot, false);
            if (startChaseButton != null) startChaseButton.interactable = false;
        }

        private void OnEnable()
        {
            BindListeners();
        }

        private void OnDisable()
        {
            UnbindListeners();
        }

        private void OnDestroy()
        {
            UnbindListeners();
        }

        public void Configure(MatchFlowCoordinator matchCoordinator,
            IList<PlayerRecord> secondInningsBattingRoster,
            IList<PlayerRecord> secondInningsBowlingRoster)
        {
            coordinator = matchCoordinator;
            battingOptions.Clear();
            bowlingOptions.Clear();
            CopyValidRoster(secondInningsBattingRoster, battingOptions);
            CopyValidRoster(secondInningsBowlingRoster, bowlingOptions);
            configured = coordinator != null && battingOptions.Count >= 2 && bowlingOptions.Count >= 1;
            resultFinalized = false;

            PopulateDropdown(strikerDropdown, battingOptions);
            PopulateDropdown(nonStrikerDropdown, battingOptions);
            PopulateDropdown(openingBowlerDropdown, bowlingOptions);
            BindListeners();
            RefreshSelectionValidity();
            SetActive(inningsBreakRoot, false);
            SetActive(matchResultRoot, false);
            SetStatus(configured ? "Choose two different opening batters and an opening bowler."
                : "Waiting for match coordinator and valid team rosters.");
        }

        private void Update()
        {
            if (!configured || coordinator == null || resultFinalized) return;

            if (coordinator.SessionPhase == MatchSessionPhase.FirstInningsAwaitingClose)
                ShowInningsBreak();

            if (coordinator.SessionPhase == MatchSessionPhase.SecondInningsAwaitingClose)
            {
                if (coordinator.FinalizeMatch())
                    ShowMatchResult();
            }
            else if (coordinator.SessionPhase == MatchSessionPhase.Completed)
            {
                ShowMatchResult();
            }
        }

        private void ShowInningsBreak()
        {
            if (matchResultRoot != null && matchResultRoot.activeSelf) return;
            SetActive(inningsBreakRoot, true);
            SetActive(matchResultRoot, false);
            InningsSnapshot score = coordinator.Score;
            if (firstInningsScoreText != null)
                firstInningsScoreText.text = "FIRST INNINGS  " + score.runs + "/" + score.wickets +
                    "  (" + (score.legalBalls / 6) + "." + (score.legalBalls % 6) + " overs)";
            if (targetText != null)
                targetText.text = "TARGET  " + (score.runs + 1);
            RefreshSelectionValidity();
        }

        private void ShowMatchResult()
        {
            MatchResult result = coordinator != null ? coordinator.MatchResult : null;
            if (result == null) return;
            resultFinalized = true;
            SetActive(inningsBreakRoot, false);
            SetActive(matchResultRoot, true);
            if (resultSummaryText != null) resultSummaryText.text = FormatResultSummary(result);
            if (firstInningsResultText != null)
                firstInningsResultText.text = result.firstBattingTeamId + "  " +
                    result.firstInningsRuns + "/" + result.firstInningsWickets + "  (" +
                    FormatOvers(result.firstInningsLegalBalls) + ")";
            if (secondInningsResultText != null)
                secondInningsResultText.text = result.secondBattingTeamId + "  " +
                    result.secondInningsRuns + "/" + result.secondInningsWickets + "  (" +
                    FormatOvers(result.secondInningsLegalBalls) + ")";
        }

        public static string FormatResultSummary(MatchResult result)
        {
            if (result == null) return "Match result unavailable";
            if (!string.IsNullOrWhiteSpace(result.summary)) return result.summary;
            return result.resultType == MatchResultType.Tie ? "Match tied."
                : !string.IsNullOrWhiteSpace(result.winnerTeamId)
                    ? result.winnerTeamId + " won."
                    : "Match completed.";
        }

        private void OnSelectionChanged(int ignored)
        {
            RefreshSelectionValidity();
        }

        public void RefreshSelectionValidity()
        {
            PlayerRecord striker = Selected(strikerDropdown, battingOptions);
            PlayerRecord nonStriker = Selected(nonStrikerDropdown, battingOptions);
            PlayerRecord bowler = Selected(openingBowlerDropdown, bowlingOptions);
            bool valid = configured && striker != null && nonStriker != null && bowler != null &&
                !string.Equals(striker.playerId, nonStriker.playerId, StringComparison.Ordinal);
            if (startChaseButton != null) startChaseButton.interactable = valid;
            if (!valid && configured)
                SetStatus("Select two different batters and one bowler from the supplied second-innings rosters.");
            else if (valid)
                SetStatus("Lineup ready. Start the second innings when confirmed.");
        }

        public void StartChase()
        {
            if (!configured || coordinator == null) return;
            PlayerRecord striker = Selected(strikerDropdown, battingOptions);
            PlayerRecord nonStriker = Selected(nonStrikerDropdown, battingOptions);
            PlayerRecord bowler = Selected(openingBowlerDropdown, bowlingOptions);
            if (striker == null || nonStriker == null || bowler == null ||
                striker.playerId == nonStriker.playerId)
            {
                RefreshSelectionValidity();
                return;
            }

            bool started = coordinator.StartSecondInnings(
                striker.playerId, DisplayName(striker),
                nonStriker.playerId, DisplayName(nonStriker),
                bowler.playerId, DisplayName(bowler));
            if (started)
            {
                SetActive(inningsBreakRoot, false);
                SetStatus("Second innings started.");
            }
            else
            {
                SetStatus("The match is not ready to start the chase. Check the innings state and selected players.");
            }
        }

        private void BindListeners()
        {
            if (listenersBound) return;
            if (startChaseButton != null) startChaseButton.onClick.AddListener(StartChase);
            if (strikerDropdown != null) strikerDropdown.onValueChanged.AddListener(OnSelectionChanged);
            if (nonStrikerDropdown != null) nonStrikerDropdown.onValueChanged.AddListener(OnSelectionChanged);
            if (openingBowlerDropdown != null) openingBowlerDropdown.onValueChanged.AddListener(OnSelectionChanged);
            listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (!listenersBound) return;
            if (startChaseButton != null) startChaseButton.onClick.RemoveListener(StartChase);
            if (strikerDropdown != null) strikerDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
            if (nonStrikerDropdown != null) nonStrikerDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
            if (openingBowlerDropdown != null) openingBowlerDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
            listenersBound = false;
        }

        private static void CopyValidRoster(IList<PlayerRecord> source, List<PlayerRecord> destination)
        {
            if (source == null) return;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (PlayerRecord player in source)
            {
                if (player == null || string.IsNullOrWhiteSpace(player.playerId) ||
                    string.IsNullOrWhiteSpace(player.displayName) || !seen.Add(player.playerId)) continue;
                destination.Add(player);
            }
        }

        private static void PopulateDropdown(Dropdown dropdown, List<PlayerRecord> players)
        {
            if (dropdown == null) return;
            var labels = new List<string> { "Select player" };
            foreach (PlayerRecord player in players)
                labels.Add(DisplayName(player) + " — " + player.role);
            dropdown.ClearOptions();
            dropdown.AddOptions(labels);
            dropdown.value = 0;
            dropdown.RefreshShownValue();
        }

        private static PlayerRecord Selected(Dropdown dropdown, List<PlayerRecord> players)
        {
            int index = dropdown == null ? -1 : dropdown.value - 1;
            return index >= 0 && index < players.Count ? players[index] : null;
        }

        private static string DisplayName(PlayerRecord player)
        {
            return player == null ? string.Empty : player.displayName.Trim();
        }

        private static string FormatOvers(int legalBalls)
        {
            return (Math.Max(0, legalBalls) / 6) + "." + (Math.Max(0, legalBalls) % 6);
        }

        private void SetStatus(string value)
        {
            if (inningsBreakStatusText != null) inningsBreakStatusText.text = value ?? string.Empty;
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active) target.SetActive(active);
        }
    }
}
