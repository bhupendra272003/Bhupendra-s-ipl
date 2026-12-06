using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using IPLLegends.Rules;
using IPLLegends.Tournament;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// uGUI tournament dashboard. Match/career owners feed results and persist the emitted snapshots.
    /// </summary>
    public sealed class TournamentDashboardPanel : MonoBehaviour
    {
        [Header("Dashboard labels")]
        [SerializeField] private Text seasonTitleText;
        [SerializeField] private Text pointsTableText;
        [SerializeField] private Text fixtureListText;
        [SerializeField] private Text playoffBracketText;
        [SerializeField] private Text championText;
        [SerializeField] private Text statusText;
        [SerializeField] private Text selectedFixtureText;
        [Header("Actions")]
        [SerializeField] private Button generatePlayoffsButton;
        [SerializeField] private Dropdown fixtureDropdown;

        private TournamentService tournament;
        private readonly List<string> visibleFixtureIds = new List<string>();
        private bool rebuildingFixtureDropdown;
        private bool listenersBound;
        public event Action<TournamentSnapshot> TournamentChanged;
        public event Action<TournamentFixture> FixtureSelected;

        private void OnEnable()
        {
            BindListeners();
            Refresh();
        }

        private void OnDisable()
        {
            UnbindListeners();
        }

        private void BindListeners()
        {
            if (listenersBound) return;
            if (generatePlayoffsButton != null) generatePlayoffsButton.onClick.AddListener(GeneratePlayoffs);
            if (fixtureDropdown != null) fixtureDropdown.onValueChanged.AddListener(OnFixtureChanged);
            listenersBound = true;
        }

        private void UnbindListeners()
        {
            if (generatePlayoffsButton != null) generatePlayoffsButton.onClick.RemoveListener(GeneratePlayoffs);
            if (fixtureDropdown != null) fixtureDropdown.onValueChanged.RemoveListener(OnFixtureChanged);
            listenersBound = false;
        }

        public void Bind(TournamentService service)
        {
            tournament = service;
            UnbindListeners();
            BindListeners();
            SetStatus(tournament == null ? "No tournament loaded." : "Tournament loaded.");
            Refresh();
        }

        public void Refresh()
        {
            if (tournament == null)
            {
                SetText(seasonTitleText, "IPL LEGENDS — Tournament");
                SetText(pointsTableText, "No points table available.");
                SetText(fixtureListText, "No fixtures available.");
                SetText(playoffBracketText, "Playoffs not generated.");
                SetText(championText, "Champion: —");
                SetText(selectedFixtureText, "No fixture selected.");
                RebuildFixtureDropdown(null);
                if (generatePlayoffsButton != null) generatePlayoffsButton.interactable = false;
                return;
            }

            SetText(seasonTitleText, "IPL LEGENDS — " + tournament.SeasonYear + " | " +
                tournament.OversPerSide + " overs");
            SetText(pointsTableText, TournamentTextFormatter.FormatPointsTable(tournament));
            SetText(fixtureListText, TournamentTextFormatter.FormatFixtures(tournament));
            SetText(playoffBracketText, TournamentTextFormatter.FormatPlayoffBracket(tournament));
            SetText(championText, TournamentTextFormatter.FormatChampion(tournament));
            RebuildFixtureDropdown(tournament);
            if (generatePlayoffsButton != null)
                generatePlayoffsButton.interactable = CanGeneratePlayoffs(tournament);
        }

        public void RecordLeagueResult(string fixtureId, MatchResult result)
        {
            EnsureTournament();
            tournament.RecordLeagueResult(fixtureId, result);
            NotifyChanged();
        }

        public void RecordNoResult(string fixtureId)
        {
            EnsureTournament();
            tournament.RecordNoResult(fixtureId);
            NotifyChanged();
        }

        public void RecordPlayoffResult(string fixtureId, MatchResult result)
        {
            EnsureTournament();
            tournament.RecordPlayoffResult(fixtureId, result);
            NotifyChanged();
        }

        public void GeneratePlayoffs()
        {
            if (tournament == null)
            {
                SetStatus("Load a tournament before generating playoffs.");
                return;
            }
            try
            {
                tournament.GeneratePlayoffs();
                SetStatus("Playoff bracket generated.");
                NotifyChanged();
            }
            catch (InvalidOperationException exception)
            {
                SetStatus(exception.Message);
                Refresh();
            }
        }

        private void RebuildFixtureDropdown(TournamentService service)
        {
            visibleFixtureIds.Clear();
            if (fixtureDropdown == null) return;
            var options = new List<string> { "Select a fixture" };
            if (service != null)
            {
                foreach (TournamentFixture fixture in service.Fixtures)
                {
                    visibleFixtureIds.Add(fixture.fixtureId);
                    options.Add(fixture.fixtureId + " | " + fixture.homeTeamId + " vs " + fixture.awayTeamId +
                        " | " + fixture.stage + " | " + fixture.status);
                }
            }

            rebuildingFixtureDropdown = true;
            fixtureDropdown.ClearOptions();
            fixtureDropdown.AddOptions(options);
            fixtureDropdown.value = 0;
            fixtureDropdown.interactable = visibleFixtureIds.Count > 0;
            SetText(selectedFixtureText, visibleFixtureIds.Count > 0 ? "Select a fixture to view details." : "No fixtures available.");
            fixtureDropdown.RefreshShownValue();
            rebuildingFixtureDropdown = false;
        }

        private void OnFixtureChanged(int optionIndex)
        {
            if (rebuildingFixtureDropdown || tournament == null || optionIndex <= 0 ||
                optionIndex > visibleFixtureIds.Count) return;
            TournamentFixture fixture = tournament.GetFixture(visibleFixtureIds[optionIndex - 1]);
            SetText(selectedFixtureText, FormatSelectedFixture(fixture));
            FixtureSelected?.Invoke(fixture);
        }

        private static string FormatSelectedFixture(TournamentFixture fixture)
        {
            string score = fixture.status == TournamentFixtureStatus.Scheduled
                ? "Not played"
                : fixture.homeTeamId + " " + fixture.homeRuns + " vs " + fixture.awayRuns + " " + fixture.awayTeamId;
            string winner = string.IsNullOrWhiteSpace(fixture.winnerTeamId)
                ? string.Empty
                : "\nWinner: " + fixture.winnerTeamId;
            return fixture.fixtureId + "\nStage: " + fixture.stage + "\nStatus: " + fixture.status +
                "\nScore: " + score + winner;
        }

        private void NotifyChanged()
        {
            Refresh();
            TournamentChanged?.Invoke(tournament.ExportSnapshot());
        }

        private static bool CanGeneratePlayoffs(TournamentService service)
        {
            TournamentSnapshot snapshot = service.ExportSnapshot();
            if (snapshot.playoffsGenerated || snapshot.fixtures == null ||
                snapshot.teamIds == null || snapshot.teamIds.Count != 10 ||
                snapshot.standings == null || snapshot.standings.Count != 10) return false;
            int leagueFixtures = 0;
            foreach (TournamentFixture fixture in snapshot.fixtures)
            {
                if (fixture.stage != TournamentFixtureStage.League) continue;
                leagueFixtures++;
                if (fixture.status == TournamentFixtureStatus.Scheduled) return false;
            }
            return leagueFixtures == 90;
        }

        private void EnsureTournament()
        {
            if (tournament == null) throw new InvalidOperationException("Bind a tournament before recording a result.");
        }

        private static void SetText(Text label, string value)
        {
            if (label != null) label.text = value ?? string.Empty;
        }

        private void SetStatus(string value)
        {
            if (statusText != null) statusText.text = value ?? string.Empty;
        }
    }
}