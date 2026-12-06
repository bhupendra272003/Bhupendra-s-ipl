using System;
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
        [Header("Actions")]
        [SerializeField] private Button generatePlayoffsButton;

        private TournamentService tournament;
        public event Action<TournamentSnapshot> TournamentChanged;

        private void OnEnable()
        {
            if (generatePlayoffsButton != null) generatePlayoffsButton.onClick.AddListener(GeneratePlayoffs);
            Refresh();
        }

        private void OnDisable()
        {
            if (generatePlayoffsButton != null) generatePlayoffsButton.onClick.RemoveListener(GeneratePlayoffs);
        }

        public void Bind(TournamentService service)
        {
            tournament = service;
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
                if (generatePlayoffsButton != null) generatePlayoffsButton.interactable = false;
                return;
            }

            SetText(seasonTitleText, "IPL LEGENDS — " + tournament.SeasonYear + " | " +
                tournament.OversPerSide + " overs");
            SetText(pointsTableText, TournamentTextFormatter.FormatPointsTable(tournament));
            SetText(fixtureListText, TournamentTextFormatter.FormatFixtures(tournament));
            SetText(playoffBracketText, TournamentTextFormatter.FormatPlayoffBracket(tournament));
            SetText(championText, TournamentTextFormatter.FormatChampion(tournament));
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

        private void NotifyChanged()
        {
            Refresh();
            TournamentChanged?.Invoke(tournament.ExportSnapshot());
        }

        private static bool CanGeneratePlayoffs(TournamentService service)
        {
            TournamentSnapshot snapshot = service.ExportSnapshot();
            if (snapshot.playoffsGenerated || snapshot.fixtures == null) return false;
            foreach (TournamentFixture fixture in snapshot.fixtures)
                if (fixture.stage == TournamentFixtureStage.League &&
                    fixture.status == TournamentFixtureStatus.Scheduled) return false;
            return true;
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