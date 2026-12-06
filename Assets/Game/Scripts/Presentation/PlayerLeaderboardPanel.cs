using System.Collections.Generic;
using System.Text;
using IPLLegends.Players;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>Renders tournament or franchise-scoped player rankings into assigned uGUI controls.</summary>
    public sealed class PlayerLeaderboardPanel : MonoBehaviour
    {
        [SerializeField] private MatchFlowCoordinator matchFlow;
        [SerializeField] private Dropdown categoryDropdown;
        [SerializeField] private Dropdown teamDropdown;
        [SerializeField] private Text leaderboardText;
        [SerializeField] private List<string> franchiseIds = new List<string>();

        private readonly List<PerformanceCategory> categories = new List<PerformanceCategory>
        {
            PerformanceCategory.OrangeCap, PerformanceCategory.PurpleCap, PerformanceCategory.MostFours,
            PerformanceCategory.MostSixes, PerformanceCategory.BestStrikeRate, PerformanceCategory.BestBattingAverage,
            PerformanceCategory.BestEconomy, PerformanceCategory.BestBowlingFigures, PerformanceCategory.MostCatches,
            PerformanceCategory.MostRunOuts, PerformanceCategory.MostStumpings, PerformanceCategory.TopFielder
        };

        private void Awake() { PopulateOptions(); }
        private void OnEnable()
        {
            if (categoryDropdown != null) categoryDropdown.onValueChanged.AddListener(OnSelectionChanged);
            if (teamDropdown != null) teamDropdown.onValueChanged.AddListener(OnSelectionChanged);
            if (matchFlow != null) matchFlow.DeliveryScored += OnDeliveryScored;
            Refresh();
        }
        private void OnDisable()
        {
            if (categoryDropdown != null) categoryDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
            if (teamDropdown != null) teamDropdown.onValueChanged.RemoveListener(OnSelectionChanged);
            if (matchFlow != null) matchFlow.DeliveryScored -= OnDeliveryScored;
        }
        public void Refresh()
        {
            if (leaderboardText == null) return;
            if (matchFlow == null) { leaderboardText.text = "Leaderboard service is not assigned."; return; }
            int categoryIndex = categoryDropdown == null ? 0 : Mathf.Clamp(categoryDropdown.value, 0, categories.Count - 1);
            int teamIndex = teamDropdown == null ? 0 : Mathf.Clamp(teamDropdown.value, 0, franchiseIds.Count);
            string teamId = teamIndex == 0 ? null : franchiseIds[teamIndex - 1];
            var entries = matchFlow.Performance.GetLeaderboard(categories[categoryIndex], teamId);
            var text = new StringBuilder();
            text.AppendLine(Title(categories[categoryIndex]));
            text.AppendLine(string.IsNullOrEmpty(teamId) ? "Tournament leaderboard" : "Team: " + teamId);
            text.AppendLine("--------------------------------");
            foreach (var entry in entries)
            {
                var p = entry.performance;
                text.Append(entry.rank).Append(". ").Append(string.IsNullOrWhiteSpace(p.displayName) ? p.playerId : p.displayName).Append("  ");
                text.Append(Primary(categories[categoryIndex], p)).AppendLine();
            }
            if (entries.Count == 0) text.AppendLine("No qualified player records yet.");
            leaderboardText.text = text.ToString();
        }
        private void PopulateOptions()
        {
            if (categoryDropdown != null)
            {
                categoryDropdown.ClearOptions();
                var labels = new List<string>();
                foreach (var category in categories) labels.Add(Title(category));
                categoryDropdown.AddOptions(labels);
            }
            if (teamDropdown != null)
            {
                teamDropdown.ClearOptions();
                var labels = new List<string> { "Tournament" };
                foreach (var id in franchiseIds) if (!string.IsNullOrWhiteSpace(id)) labels.Add(id);
                teamDropdown.AddOptions(labels);
            }
        }
        private void OnSelectionChanged(int value) => Refresh();
        private void OnDeliveryScored( IPLLegends.Rules.DeliveryOutcome outcome) => Refresh();
        private static string Primary(PerformanceCategory c, PlayerPerformanceRecord p)
        {
            switch (c)
            {
                case PerformanceCategory.OrangeCap: return p.runs + " runs";
                case PerformanceCategory.PurpleCap: return p.wickets + " wickets";
                case PerformanceCategory.MostFours: return p.fours + " fours";
                case PerformanceCategory.MostSixes: return p.sixes + " sixes";
                case PerformanceCategory.BestStrikeRate: return p.StrikeRate.ToString("0.0") + " SR";
                case PerformanceCategory.BestBattingAverage: return p.BattingAverage.ToString("0.0") + " avg";
                case PerformanceCategory.BestEconomy: return p.Economy.ToString("0.00") + " econ";
                case PerformanceCategory.BestBowlingFigures: return p.wickets + "/" + p.runsConceded;
                case PerformanceCategory.MostCatches: return p.catches + " catches";
                case PerformanceCategory.MostRunOuts: return p.runOuts + " run-outs";
                case PerformanceCategory.MostStumpings: return p.stumpings + " stumpings";
                case PerformanceCategory.TopFielder: return p.FieldingImpact + " impact";
                default: return string.Empty;
            }
        }
        private static string Title(PerformanceCategory c) => c.ToString();
    }
}
