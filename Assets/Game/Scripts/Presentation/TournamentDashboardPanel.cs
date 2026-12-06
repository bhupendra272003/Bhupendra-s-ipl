using System;
using System.Collections.Generic;
using System.Text;
using IPLLegends.Tournament;
using UnityEngine;
using UnityEngine.UI;

namespace IPLLegends.Presentation
{
    /// <summary>Offline presentation controller for the season fixtures, points table and playoff bracket.</summary>
    public sealed class TournamentDashboardPanel : MonoBehaviour
    {
        [SerializeField] private Text pointsTableText;
        [SerializeField] private Text fixtureListText;
        [SerializeField] private Text selectedFixtureText;
        [SerializeField] private Text playoffBracketText;
        [SerializeField] private Text championText;
        [SerializeField] private Dropdown fixtureFilterDropdown;
        [SerializeField] private Dropdown fixtureDropdown;
        [SerializeField] private Button refreshButton;

        private TournamentService tournament;
        private readonly List<string> visibleFixtureIds = new List<string>();
        private bool rebuildingDropdowns;
        private bool listenersBound;

        public event Action<TournamentFixture> FixtureSelected;

        private void Awake()
        {
            BindListeners();
            SetText(selectedFixtureText, "Select a fixture to view its details.");
        }

        private void OnDestroy() => UnbindListeners();

        private void BindListeners()
        {
            if (listenersBound) UnbindListeners();
            if (fixtureFilterDropdown != null)
                fixtureFilterDropdown.onValueChanged.AddListener(OnFilterChanged);
            if (fixtureDropdown != null)
                fixtureDropdown.onValueChanged.AddListener(OnFixtureChanged);
            if (refreshButton != null)
                refreshButton.onClick.AddListener(RefreshDashboard);
            listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (fixtureFilterDropdown != null)
                fixtureFilterDropdown.onValueChanged.RemoveListener(OnFilterChanged);
            if (fixtureDropdown != null)
                fixtureDropdown.onValueChanged.RemoveListener(OnFixtureChanged);
            if (refreshButton != null)
                refreshButton.onClick.RemoveListener(RefreshDashboard);
            listenersBound = false;
        }

        public void Configure(TournamentService service)
        {
            tournament = service;
            BindListeners();
            EnsureFilterOptions();
            RefreshDashboard();
        }

        public void RefreshDashboard()
        {
            if (tournament == null)
            {
                SetText(pointsTableText, "Tournament data is not loaded.");
                SetText(fixtureListText, string.Empty);
                SetText(selectedFixtureText, "No fixture selected.");
                SetText(playoffBracketText, "Playoffs not available.");
                SetText(championText, "Champion: —");
                if (fixtureDropdown != null) fixtureDropdown.interactable = false;
                return;
            }

            RenderPointsTable();
            RenderPlayoffBracket();
            RenderChampion();
            RebuildFixtureOptions();
            RenderFixtureList();
        }

        public void SetFilter(int filterIndex)
        {
            if (fixtureFilterDropdown == null) return;
            fixtureFilterDropdown.value = Mathf.Clamp(filterIndex, 0, 3);
            fixtureFilterDropdown.RefreshShownValue();
            RefreshDashboard();
        }

        private void EnsureFilterOptions()
        {
            if (fixtureFilterDropdown == null) return;
            fixtureFilterDropdown.ClearOptions();
            fixtureFilterDropdown.AddOptions(new List<string>
            {
                "All fixtures", "Upcoming", "Completed", "Playoffs"
            });
            fixtureFilterDropdown.value = 0;
            fixtureFilterDropdown.RefreshShownValue();
        }

        private void RenderPointsTable()
        {
            var table = tournament.GetPointsTable();
            var text = new StringBuilder();
            text.AppendLine("POS  TEAM   P  W  L  T  NR  PTS   NRR");
            for (int i = 0; i < table.Count; i++)
            {
                TournamentStanding row = table[i];
                text.Append(i + 1).Append("    ")
                    .Append(row.teamId).Append("    ")
                    .Append(row.played).Append("  ")
                    .Append(row.won).Append("  ")
                    .Append(row.lost).Append("  ")
                    .Append(row.tied).Append("  ")
                    .Append(row.noResults).Append("   ")
                    .Append(row.points).Append("   ")
                    .Append(row.NetRunRate.ToString("+0.000;-0.000;0.000"))
                    .AppendLine();
            }
            SetText(pointsTableText, text.ToString().TrimEnd());
        }

        private void RebuildFixtureOptions()
        {
            visibleFixtureIds.Clear();
            var labels = new List<string>();
            int filter = fixtureFilterDropdown != null ? fixtureFilterDropdown.value : 0;
            var fixtures = tournament.Fixtures;
            for (int i = 0; i < fixtures.Count; i++)
            {
                TournamentFixture fixture = fixtures[i];
                bool playoff = fixture.stage != TournamentFixtureStage.League;
                bool include = filter == 0 ||
                    (filter == 1 && !playoff && fixture.status == TournamentFixtureStatus.Scheduled) ||
                    (filter == 2 && fixture.status != TournamentFixtureStatus.Scheduled) ||
                    (filter == 3 && playoff);
                if (!include) continue;
                visibleFixtureIds.Add(fixture.fixtureId);
                labels.Add(FormatFixture(fixture));
            }

            rebuildingDropdowns = true;
            if (fixtureDropdown != null)
            {
                fixtureDropdown.ClearOptions();
                fixtureDropdown.AddOptions(labels.Count == 0
                    ? new List<string> { "No fixtures in this filter" }
                    : labels);
                fixtureDropdown.value = 0;
                fixtureDropdown.interactable = visibleFixtureIds.Count > 0;
                fixtureDropdown.RefreshShownValue();
            }
            rebuildingDropdowns = false;
            if (visibleFixtureIds.Count > 0) PresentFixture(visibleFixtureIds[0]);
            else SetText(selectedFixtureText, "No fixtures match this filter.");
        }

        private void RenderFixtureList()
        {
            var text = new StringBuilder();
            for (int i = 0; i < visibleFixtureIds.Count; i++)
            {
                TournamentFixture fixture = tournament.GetFixture(visibleFixtureIds[i]);
                text.Append(FormatFixture(fixture)).AppendLine();
            }
            SetText(fixtureListText, text.ToString().TrimEnd());
        }

        private void RenderPlayoffBracket()
        {
            TournamentSnapshot snapshot = tournament.ExportSnapshot();
            if (!snapshot.playoffsGenerated)
            {
                SetText(playoffBracketText, "Playoffs unlock after all league fixtures are completed or marked no-result.");
                return;
            }
            var text = new StringBuilder();
            AppendPlayoff(text, "Qualifier 1", "Q1");
            AppendPlayoff(text, "Eliminator", "ELIM");
            AppendPlayoff(text, "Qualifier 2", "Q2");
            AppendPlayoff(text, "Final", "FINAL");
            SetText(playoffBracketText, text.ToString().TrimEnd());
        }

        private void AppendPlayoff(StringBuilder text, string label, string fixtureId)
        {
            TournamentFixture fixture = tournament.GetFixture(fixtureId);
            text.Append(label).Append(": ");
            if (string.IsNullOrWhiteSpace(fixture.homeTeamId) || string.IsNullOrWhiteSpace(fixture.awayTeamId))
                text.Append("Awaiting qualifiers");
            else
                text.Append(fixture.homeTeamId).Append(" vs ").Append(fixture.awayTeamId);
            if (fixture.status == TournamentFixtureStatus.Completed)
                text.Append(" | Winner: ").Append(fixture.winnerTeamId);
            else if (fixture.status == TournamentFixtureStatus.NoResult)
                text.Append(" | No result");
            else
                text.Append(" | Scheduled");
            text.AppendLine();
        }

        private void RenderChampion()
        {
            SetText(championText, string.IsNullOrWhiteSpace(tournament.ChampionTeamId)
                ? "Champion: To be decided"
                : "Champion: " + tournament.ChampionTeamId);
        }

        private void OnFilterChanged(int ignored)
        {
            if (!rebuildingDropdowns) RefreshDashboard();
        }

        private void OnFixtureChanged(int index)
        {
            if (rebuildingDropdowns || index < 0 || index >= visibleFixtureIds.Count) return;
            PresentFixture(visibleFixtureIds[index]);
        }

        private void PresentFixture(string fixtureId)
        {
            TournamentFixture fixture = tournament.GetFixture(fixtureId);
            SetText(selectedFixtureText, FormatFixture(fixture) +
                "\nStage: " + fixture.stage +
                "\nStatus: " + fixture.status +
                "\nScore: " + (fixture.status == TournamentFixtureStatus.Scheduled
                    ? "Not played"
                    : fixture.homeTeamId + " " + fixture.homeRuns + " vs " + fixture.awayRuns + " " + fixture.awayTeamId) +
                (string.IsNullOrWhiteSpace(fixture.winnerTeamId) ? string.Empty : "\nWinner: " + fixture.winnerTeamId));
            FixtureSelected?.Invoke(fixture);
        }

        private static string FormatFixture(TournamentFixture fixture)
        {
            return fixture.fixtureId + " | " + fixture.homeTeamId + " vs " + fixture.awayTeamId +
                " | " + fixture.stage + " | " + fixture.status;
        }

        private static void SetText(Text target, string value)
        {
            if (target != null) target.text = value ?? string.Empty;
        }
    }
}