using System;
using IPLLegends.Rules;

namespace IPLLegends.Tournament
{
    /// <summary>
    /// Binds one selected tournament fixture to a two-innings MatchSessionCoordinator result.
    /// TournamentService remains the only authority for standings, NRR and playoff progression.
    /// </summary>
    public sealed class TournamentMatchResultCoordinator
    {
        private readonly TournamentService tournament;
        private string activeFixtureId;
        private string activeMatchId;

        public string ActiveFixtureId => activeFixtureId;
        public string ActiveMatchId => activeMatchId;
        public bool HasActiveFixture => !string.IsNullOrWhiteSpace(activeFixtureId);

        public event Action<TournamentFixture> FixtureResultRecorded;

        public TournamentMatchResultCoordinator(TournamentService tournamentService)
        {
            tournament = tournamentService ?? throw new ArgumentNullException(nameof(tournamentService));
        }

        public TournamentFixture SelectFixture(string fixtureId)
        {
            if (HasActiveFixture)
            {
                if (!string.Equals(activeFixtureId, fixtureId, StringComparison.Ordinal) ||
                    !string.IsNullOrWhiteSpace(activeMatchId))
                    throw new InvalidOperationException("Cancel or finish the active fixture before selecting another match.");
            }
            TournamentFixture fixture = tournament.GetFixture(fixtureId);
            if (fixture.status != TournamentFixtureStatus.Scheduled)
                throw new InvalidOperationException("Only a scheduled fixture can be selected for a new match.");
            if (string.IsNullOrWhiteSpace(fixture.homeTeamId) || string.IsNullOrWhiteSpace(fixture.awayTeamId))
                throw new InvalidOperationException("The fixture is waiting for its playoff qualifiers.");
            activeFixtureId = fixture.fixtureId;
            activeMatchId = null;
            return fixture;
        }

        public TournamentFixture BeginMatch(string fixtureId, string matchId)
        {
            if (string.IsNullOrWhiteSpace(matchId))
                throw new ArgumentException("A unique match session ID is required.", nameof(matchId));
            TournamentFixture fixture = SelectFixture(fixtureId);
            activeMatchId = matchId.Trim();
            return fixture;
        }

        public TournamentFixture RecordResult(MatchResult result)
        {
            EnsureActiveFixture();
            if (string.IsNullOrWhiteSpace(activeMatchId))
                throw new InvalidOperationException("BeginMatch must bind this fixture to a match session before recording a result.");
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (!string.Equals(result.matchId, activeMatchId, StringComparison.Ordinal))
                throw new ArgumentException("The match result ID does not match the active tournament fixture session.", nameof(result));

            TournamentFixture selected = tournament.GetFixture(activeFixtureId);
            if (selected.stage == TournamentFixtureStage.League)
                tournament.RecordLeagueResult(activeFixtureId, result);
            else
                tournament.RecordPlayoffResult(activeFixtureId, result);

            TournamentFixture recorded = tournament.GetFixture(activeFixtureId);
            ClearActiveFixture();
            FixtureResultRecorded?.Invoke(recorded);
            return recorded;
        }

        public TournamentFixture RecordNoResult()
        {
            EnsureActiveFixture();
            TournamentFixture selected = tournament.GetFixture(activeFixtureId);
            if (selected.stage != TournamentFixtureStage.League)
                throw new InvalidOperationException("Playoff no-results must be resolved by the season's playoff rules before advancing the bracket.");
            tournament.RecordNoResult(activeFixtureId);
            TournamentFixture recorded = tournament.GetFixture(activeFixtureId);
            ClearActiveFixture();
            FixtureResultRecorded?.Invoke(recorded);
            return recorded;
        }

        /// <summary>
        /// Resolves an abandoned playoff Super Over using the higher league-table position.
        /// The supplied MatchResult must be the tied result from the currently bound match session.
        /// </summary>
        public TournamentFixture ResolvePlayoffByLeaguePosition(MatchResult result, SuperOverSeriesService series)
        {
            EnsureActiveFixture();
            if (string.IsNullOrWhiteSpace(activeMatchId))
                throw new InvalidOperationException("BeginMatch must bind this fixture to a match session before resolving a playoff tie.");
            if (result == null) throw new ArgumentNullException(nameof(result));
            if (result.matchId != activeMatchId || result.resultType != MatchResultType.Tie ||
                result.superOverSeries == null || result.superOverSeries.status != SuperOverSeriesStatus.Abandoned)
                throw new InvalidOperationException("The active match must supply its tied result and abandoned Super Over snapshot.");
            if (series == null || series.Status != SuperOverSeriesStatus.Abandoned)
                throw new InvalidOperationException("The playoff Super Over series must be abandoned.");
            SuperOverSeriesSnapshot snapshot = series.ExportSnapshot();
            if (snapshot.matchId != activeMatchId || result.superOverSeries.matchId != activeMatchId ||
                !SameSuperOverSnapshot(result.superOverSeries, snapshot))
                throw new InvalidOperationException("The abandoned Super Over must belong to the active match session.");

            TournamentFixture selected = tournament.GetFixture(activeFixtureId);
            if (selected.stage == TournamentFixtureStage.League)
                throw new InvalidOperationException("League matches use league points for an abandoned Super Over.");
            bool teamsMatch = (result.firstBattingTeamId == selected.homeTeamId && result.secondBattingTeamId == selected.awayTeamId) ||
                              (result.firstBattingTeamId == selected.awayTeamId && result.secondBattingTeamId == selected.homeTeamId);
            if (!teamsMatch || result.firstInningsRuns != result.secondInningsRuns ||
                !string.IsNullOrWhiteSpace(result.winnerTeamId) ||
                result.oversPerSide != tournament.ExportSnapshot().oversPerSide)
                throw new InvalidOperationException("The supplied match result does not represent a tied regulation result for the selected playoff fixture.");
            tournament.ResolvePlayoffByLeaguePosition(activeFixtureId, series);
            TournamentFixture recorded = tournament.GetFixture(activeFixtureId);
            ClearActiveFixture();
            FixtureResultRecorded?.Invoke(recorded);
            return recorded;
        }

        public void CancelSelection()
        {
            if (!string.IsNullOrWhiteSpace(activeMatchId))
                throw new InvalidOperationException("A bound match session must be completed or explicitly aborted by the match lifecycle before its fixture can be released.");
            ClearActiveFixture();
        }

        private static bool SameSuperOverSnapshot(SuperOverSeriesSnapshot first, SuperOverSeriesSnapshot second)
        {
            if (first == null || second == null || first.matchId != second.matchId ||
                first.teamOneId != second.teamOneId || first.teamTwoId != second.teamTwoId ||
                first.status != second.status || first.winnerTeamId != second.winnerTeamId ||
                first.currentRoundNumber != second.currentRoundNumber ||
                first.rounds == null || second.rounds == null || first.rounds.Count != second.rounds.Count)
                return false;

            for (int i = 0; i < first.rounds.Count; i++)
            {
                SuperOverRoundSnapshot a = first.rounds[i];
                SuperOverRoundSnapshot b = second.rounds[i];
                if (a == null || b == null || a.roundNumber != b.roundNumber ||
                    a.firstBattingTeamId != b.firstBattingTeamId || a.secondBattingTeamId != b.secondBattingTeamId ||
                    a.winnerTeamId != b.winnerTeamId || a.isTied != b.isTied)
                    return false;
                if (a.firstInnings != null && b.firstInnings != null &&
                    (a.firstInnings.runs != b.firstInnings.runs || a.firstInnings.wickets != b.firstInnings.wickets ||
                     a.firstInnings.legalBalls != b.firstInnings.legalBalls)) return false;
                if ((a.firstInnings == null) != (b.firstInnings == null)) return false;
                if (a.secondInnings != null && b.secondInnings != null &&
                    (a.secondInnings.runs != b.secondInnings.runs || a.secondInnings.wickets != b.secondInnings.wickets ||
                     a.secondInnings.legalBalls != b.secondInnings.legalBalls)) return false;
                if ((a.secondInnings == null) != (b.secondInnings == null)) return false;
            }
            return true;
        }

        private void EnsureActiveFixture()
        {
            if (string.IsNullOrWhiteSpace(activeFixtureId))
                throw new InvalidOperationException("Select a tournament fixture before recording a result.");
        }

        private void ClearActiveFixture()
        {
            activeFixtureId = null;
            activeMatchId = null;
        }
    }
}