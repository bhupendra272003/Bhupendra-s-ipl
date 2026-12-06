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

            if (result.resultType == MatchResultType.Tie || result.resultType == MatchResultType.SuperOverWinner)
            {
                if (result.superOverSeries == null || result.superOverSeries.matchId != activeMatchId ||
                    result.superOverSeries.regulationSecondBattingTeamId != result.secondBattingTeamId)
                    throw new InvalidOperationException("A Super Over result must carry the matching series snapshot for this match and batting order.");
            }
            else if (result.superOverSeries != null)
                throw new InvalidOperationException("A regulation result cannot carry an unrelated Super Over series snapshot.");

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
            int maxBalls = tournament.ExportSnapshot().oversPerSide * 6;
            if (!teamsMatch || result.firstInningsRuns != result.secondInningsRuns ||
                !string.IsNullOrWhiteSpace(result.winnerTeamId) ||
                result.oversPerSide != tournament.ExportSnapshot().oversPerSide ||
                result.firstInningsLegalBalls < 0 || result.secondInningsLegalBalls < 0 ||
                result.firstInningsLegalBalls > maxBalls || result.secondInningsLegalBalls > maxBalls ||
                result.firstInningsWickets < 0 || result.firstInningsWickets > 10 ||
                result.secondInningsWickets < 0 || result.secondInningsWickets > 10 ||
                result.superOverSeries.regulationSecondBattingTeamId != result.secondBattingTeamId)
                throw new InvalidOperationException("The supplied match result does not represent a valid tied regulation result for the selected playoff fixture.");
            tournament.ResolvePlayoffByLeaguePosition(activeFixtureId, series, result);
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
                first.regulationSecondBattingTeamId != second.regulationSecondBattingTeamId ||
                first.status != second.status || first.winnerTeamId != second.winnerTeamId ||
                first.currentRoundNumber != second.currentRoundNumber ||
                first.nextRoundFirstBattingTeamId != second.nextRoundFirstBattingTeamId ||
                first.teamOnePreviousBowlerId != second.teamOnePreviousBowlerId ||
                first.teamTwoPreviousBowlerId != second.teamTwoPreviousBowlerId ||
                first.teamOneSelectedBallId != second.teamOneSelectedBallId ||
                first.teamTwoSelectedBallId != second.teamTwoSelectedBallId ||
                first.teamOnePreviousBowlingEndId != second.teamOnePreviousBowlingEndId ||
                first.teamTwoPreviousBowlingEndId != second.teamTwoPreviousBowlingEndId ||
                !SameStringList(first.teamOneDismissedInSuperOvers, second.teamOneDismissedInSuperOvers) ||
                !SameStringList(first.teamTwoDismissedInSuperOvers, second.teamTwoDismissedInSuperOvers) ||
                first.rounds == null || second.rounds == null || first.rounds.Count != second.rounds.Count)
                return false;

            for (int i = 0; i < first.rounds.Count; i++)
            {
                SuperOverRoundSnapshot a = first.rounds[i];
                SuperOverRoundSnapshot b = second.rounds[i];
                if (a == null || b == null || a.roundNumber != b.roundNumber ||
                    a.firstBattingTeamId != b.firstBattingTeamId || a.secondBattingTeamId != b.secondBattingTeamId ||
                    a.winnerTeamId != b.winnerTeamId || a.isTied != b.isTied || a.isAbandoned != b.isAbandoned ||
                    !SameNomination(a.firstTeamNomination, b.firstTeamNomination) ||
                    !SameNomination(a.secondTeamNomination, b.secondTeamNomination) ||
                    !SameInnings(a.firstInnings, b.firstInnings) ||
                    !SameInnings(a.secondInnings, b.secondInnings))
                    return false;
            }
            return true;
        }

        private static bool SameNomination(SuperOverTeamNomination a, SuperOverTeamNomination b)
        {
            return a == null ? b == null : b != null && a.teamId == b.teamId &&
                a.bowlerId == b.bowlerId && a.selectedBallId == b.selectedBallId &&
                a.bowlingEndId == b.bowlingEndId && SameStringList(a.batterIds, b.batterIds);
        }

        private static bool SameInnings(SuperOverInningsResult a, SuperOverInningsResult b)
        {
            return a == null ? b == null : b != null && a.battingTeamId == b.battingTeamId &&
                a.bowlingTeamId == b.bowlingTeamId && a.bowlerId == b.bowlerId &&
                a.runs == b.runs && a.wickets == b.wickets && a.legalBalls == b.legalBalls &&
                a.unsuccessfulReviewsUsed == b.unsuccessfulReviewsUsed && a.isComplete == b.isComplete &&
                a.completionReason == b.completionReason &&
                SameStringList(a.dismissedBatterIds, b.dismissedBatterIds);
        }

        private static bool SameStringList(System.Collections.Generic.List<string> a,
            System.Collections.Generic.List<string> b)
        {
            if (a == null || b == null) return a == b;
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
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