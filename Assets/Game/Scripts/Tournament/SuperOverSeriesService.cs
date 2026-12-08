using System;
using System.Collections.Generic;
using IPLLegends.Rules;

namespace IPLLegends.Tournament
{
    /// <summary>
    /// Rules-driven repeated Super Over series. The match scene submits adjudicated deliveries;
    /// this service owns the one-over/two-wicket limits and repeat-round eligibility.
    /// </summary>
    public sealed class SuperOverSeriesService
    {
        private sealed class InningsScorer
        {
            private readonly string battingTeamId;
            private readonly string bowlingTeamId;
            private readonly string bowlerId;
            private readonly HashSet<string> eligibleBatters;
            private readonly int target;
            private readonly List<string> dismissed = new List<string>();

            public int Runs { get; private set; }
            public int Wickets { get; private set; }
            public int LegalBalls { get; private set; }
            public int UnsuccessfulReviewsUsed { get; private set; }
            public bool IsComplete { get; private set; }
            public string CompletionReason { get; private set; }
            public string BattingTeamId => battingTeamId;
            public string BowlingTeamId => bowlingTeamId;
            public string BowlerId => bowlerId;

            public InningsScorer(string battingTeam, string bowlingTeam, string bowler,
                IList<string> batterIds, int targetRuns)
            {
                battingTeamId = battingTeam;
                bowlingTeamId = bowlingTeam;
                bowlerId = bowler;
                target = targetRuns;
                eligibleBatters = new HashSet<string>(batterIds, StringComparer.Ordinal);
            }

            public bool RegisterUnsuccessfulReview()
            {
                if (IsComplete || UnsuccessfulReviewsUsed >= 1) return false;
                UnsuccessfulReviewsUsed++;
                return true;
            }

            public void RegisterDelivery(DeliveryOutcome outcome)
            {
                if (IsComplete) throw new InvalidOperationException("The Super Over innings is already complete.");
                if (outcome == null) throw new ArgumentNullException(nameof(outcome));
                outcome.Validate();
                if (outcome.bowlerId != bowlerId)
                    throw new InvalidOperationException("Only the nominated Super Over bowler may deliver this innings.");
                if (!eligibleBatters.Contains(outcome.strikerId))
                    throw new InvalidOperationException("The striker must be one of the three nominated Super Over batters.");
                if (dismissed.Contains(outcome.strikerId))
                    throw new InvalidOperationException("A dismissed batter cannot return during the same Super Over innings.");
                if (outcome.isWicket && !eligibleBatters.Contains(outcome.dismissedPlayerId))
                    throw new InvalidOperationException("The dismissed batter must be one of the nominated Super Over batters.");
                if (outcome.isWicket && dismissed.Contains(outcome.dismissedPlayerId))
                    throw new InvalidOperationException("A batter cannot be dismissed twice in the same Super Over innings.");

                Runs += outcome.TotalRuns;
                if (outcome.IsLegalBall) LegalBalls++;
                if (outcome.isWicket)
                {
                    Wickets++;
                    dismissed.Add(outcome.dismissedPlayerId);
                }

                if (target > 0 && Runs >= target) Finish("Target reached");
                else if (Wickets >= 2) Finish("Two wickets lost");
                else if (LegalBalls >= 6) Finish("One over completed");
            }

            public SuperOverInningsResult ExportResult()
            {
                return new SuperOverInningsResult
                {
                    battingTeamId = battingTeamId,
                    bowlingTeamId = bowlingTeamId,
                    bowlerId = bowlerId,
                    runs = Runs,
                    wickets = Wickets,
                    legalBalls = LegalBalls,
                    unsuccessfulReviewsUsed = UnsuccessfulReviewsUsed,
                    isComplete = IsComplete,
                    completionReason = CompletionReason,
                    dismissedBatterIds = new List<string>(dismissed)
                };
            }

            private void Finish(string reason)
            {
                IsComplete = true;
                CompletionReason = reason;
            }
        }

        private readonly SuperOverSeriesSnapshot data;
        private readonly HashSet<string> teamOneRoster;
        private readonly HashSet<string> teamTwoRoster;
        private readonly Dictionary<string, SuperOverTeamNomination> nominations =
            new Dictionary<string, SuperOverTeamNomination>(StringComparer.Ordinal);
        private SuperOverRoundSnapshot activeRound;
        private InningsScorer activeInnings;
        private InningsScorer firstInningsScorer;

        public SuperOverSeriesStatus Status => data.status;
        public string WinnerTeamId => data.winnerTeamId;
        public int CurrentRoundNumber => data.currentRoundNumber;
        public string BattingTeamId => activeInnings == null ? null : activeInnings.BattingTeamId;
        public string BowlingTeamId => activeInnings == null ? null : activeInnings.BowlingTeamId;
        public int CurrentRuns => activeInnings == null ? 0 : activeInnings.Runs;
        public int CurrentWickets => activeInnings == null ? 0 : activeInnings.Wickets;
        public int CurrentLegalBalls => activeInnings == null ? 0 : activeInnings.LegalBalls;
        public int CurrentUnsuccessfulReviewsUsed => activeInnings == null ? 0 : activeInnings.UnsuccessfulReviewsUsed;
        public int FirstInningsWickets => activeRound == null || activeRound.firstInnings == null ? 0 : activeRound.firstInnings.wickets;

        public SuperOverSeriesService(string matchId, string teamOneId, string teamTwoId,
            string teamBattedSecondInRegulation, IList<string> teamOneMatchRoster,
            IList<string> teamTwoMatchRoster)
        {
            if (string.IsNullOrWhiteSpace(matchId)) throw new ArgumentException("Match ID is required.", nameof(matchId));
            string normalizedTeamOne = teamOneId == null ? string.Empty : teamOneId.Trim();
            string normalizedTeamTwo = teamTwoId == null ? string.Empty : teamTwoId.Trim();
            string normalizedSecondBatting = teamBattedSecondInRegulation == null ? string.Empty : teamBattedSecondInRegulation.Trim();
            if (string.IsNullOrWhiteSpace(normalizedTeamOne) || string.IsNullOrWhiteSpace(normalizedTeamTwo) ||
                normalizedTeamOne == normalizedTeamTwo)
                throw new ArgumentException("Two distinct match teams are required.");
            if (normalizedSecondBatting != normalizedTeamOne && normalizedSecondBatting != normalizedTeamTwo)
                throw new ArgumentException("The regulation second-batting team must be one of the match teams.", nameof(teamBattedSecondInRegulation));
            this.teamOneRoster = new HashSet<string>(ValidateRoster(teamOneMatchRoster, nameof(teamOneMatchRoster)), StringComparer.Ordinal);
            this.teamTwoRoster = new HashSet<string>(ValidateRoster(teamTwoMatchRoster, nameof(teamTwoMatchRoster)), StringComparer.Ordinal);
            foreach (string playerId in this.teamOneRoster)
                if (this.teamTwoRoster.Contains(playerId))
                    throw new ArgumentException("A player cannot belong to both Super Over match squads.");
            data = new SuperOverSeriesSnapshot
            {
                matchId = matchId.Trim(),
                teamOneId = normalizedTeamOne,
                teamTwoId = normalizedTeamTwo,
                regulationSecondBattingTeamId = normalizedSecondBatting,
                nextRoundFirstBattingTeamId = normalizedSecondBatting,
                currentRoundNumber = 1,
                status = SuperOverSeriesStatus.AwaitingNominations
            };
        }

        public void NominateTeam(string teamId, IList<string> batterIds, string bowlerId,
            string selectedBallId, string bowlingEndId)
        {
            if (data.status != SuperOverSeriesStatus.AwaitingNominations &&
                data.status != SuperOverSeriesStatus.TieRequiresNextRound)
                throw new InvalidOperationException("Team nominations can only be submitted before a Super Over round.");
            string normalizedTeamId = teamId == null ? string.Empty : teamId.Trim();
            string normalizedBowlerId = bowlerId == null ? string.Empty : bowlerId.Trim();
            string normalizedBallId = selectedBallId == null ? string.Empty : selectedBallId.Trim();
            string normalizedEndId = bowlingEndId == null ? string.Empty : bowlingEndId.Trim();
            if (normalizedTeamId != data.teamOneId && normalizedTeamId != data.teamTwoId)
                throw new ArgumentException("The nominated team is not part of this match.", nameof(teamId));
            if (batterIds == null || batterIds.Count != 3)
                throw new ArgumentException("Exactly three nominated batters are required.", nameof(batterIds));
            if (string.IsNullOrWhiteSpace(normalizedBowlerId) || string.IsNullOrWhiteSpace(normalizedBallId) ||
                string.IsNullOrWhiteSpace(normalizedEndId))
                throw new ArgumentException("A nominated bowler, selected ball and bowling end are required.");

            HashSet<string> roster = normalizedTeamId == data.teamOneId ? teamOneRoster : teamTwoRoster;
            var normalizedBatters = new List<string>();
            var uniqueBatters = new HashSet<string>(StringComparer.Ordinal);
            foreach (string batterId in batterIds)
            {
                string normalizedBatterId = batterId == null ? string.Empty : batterId.Trim();
                if (string.IsNullOrWhiteSpace(normalizedBatterId) || !roster.Contains(normalizedBatterId) ||
                    !uniqueBatters.Add(normalizedBatterId))
                    throw new ArgumentException("All three nominated batters must be distinct players in the match squad.", nameof(batterIds));
                if (WasDismissedInPreviousSuperOver(normalizedTeamId, normalizedBatterId))
                    throw new InvalidOperationException("A batter dismissed in a previous Super Over cannot bat in the next Super Over.");
                normalizedBatters.Add(normalizedBatterId);
            }
            if (!roster.Contains(normalizedBowlerId))
                throw new ArgumentException("The nominated bowler must be in the match squad.", nameof(bowlerId));
            if (WasPreviousSuperOverBowler(normalizedTeamId, normalizedBowlerId))
                throw new InvalidOperationException("A bowler who bowled the previous Super Over cannot bowl the next Super Over.");

            string previousBall = normalizedTeamId == data.teamOneId ? data.teamOneSelectedBallId : data.teamTwoSelectedBallId;
            string previousEnd = normalizedTeamId == data.teamOneId ? data.teamOnePreviousBowlingEndId : data.teamTwoPreviousBowlingEndId;
            if (!string.IsNullOrWhiteSpace(previousBall) && previousBall != normalizedBallId)
                throw new InvalidOperationException("The same ball selected by this team must be reused in subsequent Super Overs.");
            if (!string.IsNullOrWhiteSpace(previousEnd) && previousEnd == normalizedEndId)
                throw new InvalidOperationException("The team must bowl the next Super Over from the opposite end.");

            nominations[normalizedTeamId] = new SuperOverTeamNomination
            {
                teamId = normalizedTeamId,
                batterIds = normalizedBatters,
                bowlerId = normalizedBowlerId,
                selectedBallId = normalizedBallId,
                bowlingEndId = normalizedEndId
            };
        }

        public void StartRound()
        {
            if (data.status != SuperOverSeriesStatus.AwaitingNominations &&
                data.status != SuperOverSeriesStatus.TieRequiresNextRound)
                throw new InvalidOperationException("The Super Over series is not waiting for a new round.");
            if (!nominations.ContainsKey(data.teamOneId) || !nominations.ContainsKey(data.teamTwoId))
                throw new InvalidOperationException("Both teams must submit their Super Over nominations.");

            string firstBatting = data.nextRoundFirstBattingTeamId;
            string secondBatting = OtherTeam(firstBatting);
            SuperOverTeamNomination first = nominations[firstBatting];
            SuperOverTeamNomination second = nominations[secondBatting];

            activeRound = new SuperOverRoundSnapshot
            {
                roundNumber = data.currentRoundNumber,
                firstBattingTeamId = firstBatting,
                secondBattingTeamId = secondBatting,
                firstTeamNomination = Clone(first),
                secondTeamNomination = Clone(second)
            };
            firstInningsScorer = new InningsScorer(firstBatting, secondBatting,
                second.bowlerId, first.batterIds, 0);
            activeInnings = firstInningsScorer;
            data.status = SuperOverSeriesStatus.FirstInnings;
        }

        public bool RegisterUnsuccessfulReview()
        {
            if (data.status != SuperOverSeriesStatus.FirstInnings && data.status != SuperOverSeriesStatus.SecondInnings)
                return false;
            return activeInnings != null && activeInnings.RegisterUnsuccessfulReview();
        }

        public void RegisterDelivery(DeliveryOutcome outcome)
        {
            if (data.status != SuperOverSeriesStatus.FirstInnings &&
                data.status != SuperOverSeriesStatus.SecondInnings)
                throw new InvalidOperationException("The Super Over series is not accepting deliveries.");

            activeInnings.RegisterDelivery(outcome);
            if (!activeInnings.IsComplete) return;

            if (data.status == SuperOverSeriesStatus.FirstInnings)
            {
                activeRound.firstInnings = activeInnings.ExportResult();
                SuperOverTeamNomination first = nominations[activeRound.firstBattingTeamId];
                SuperOverTeamNomination second = nominations[activeRound.secondBattingTeamId];
                activeInnings = new InningsScorer(activeRound.secondBattingTeamId,
                    activeRound.firstBattingTeamId, first.bowlerId, second.batterIds,
                    checked(activeInnings.Runs + 1));
                data.status = SuperOverSeriesStatus.SecondInnings;
                return;
            }

            activeRound.secondInnings = activeInnings.ExportResult();
            FinalizeRound();
        }

        public void Abandon()
        {
            if (data.status == SuperOverSeriesStatus.Completed)
                throw new InvalidOperationException("A completed Super Over series cannot be abandoned.");
            if (data.status == SuperOverSeriesStatus.Abandoned)
                throw new InvalidOperationException("The Super Over series is already abandoned.");
            if (activeRound != null && activeInnings != null)
            {
                activeRound.isAbandoned = true;
                if (data.status == SuperOverSeriesStatus.FirstInnings)
                    activeRound.firstInnings = activeInnings.ExportResult();
                else if (data.status == SuperOverSeriesStatus.SecondInnings)
                    activeRound.secondInnings = activeInnings.ExportResult();
                data.rounds.Add(Clone(activeRound));
            }
            data.status = SuperOverSeriesStatus.Abandoned;
            activeInnings = null;
            firstInningsScorer = null;
            activeRound = null;
        }

        public SuperOverSeriesSnapshot ExportSnapshot() => Clone(data);

        public static SuperOverSeriesSnapshot CloneSnapshot(SuperOverSeriesSnapshot snapshot) => Clone(snapshot);

        private void FinalizeRound()
        {
            int firstRuns = activeRound.firstInnings.runs;
            int secondRuns = activeRound.secondInnings.runs;
            if (secondRuns > firstRuns)
            {
                activeRound.winnerTeamId = activeRound.secondBattingTeamId;
                data.winnerTeamId = activeRound.winnerTeamId;
                data.status = SuperOverSeriesStatus.Completed;
            }
            else if (firstRuns > secondRuns)
            {
                activeRound.winnerTeamId = activeRound.firstBattingTeamId;
                data.winnerTeamId = activeRound.winnerTeamId;
                data.status = SuperOverSeriesStatus.Completed;
            }
            else
            {
                activeRound.isTied = true;
                data.status = SuperOverSeriesStatus.TieRequiresNextRound;
                data.nextRoundFirstBattingTeamId = activeRound.secondBattingTeamId;
            }

            data.rounds.Add(Clone(activeRound));
            RememberRoundRestrictions(activeRound);
            nominations.Clear();
            activeRound = null;
            activeInnings = null;
            firstInningsScorer = null;
            if (data.status == SuperOverSeriesStatus.TieRequiresNextRound)
                data.currentRoundNumber++;
        }

        private void RememberRoundRestrictions(SuperOverRoundSnapshot round)
        {
            SuperOverTeamNomination teamOneNomination =
                round.firstTeamNomination.teamId == data.teamOneId ? round.firstTeamNomination : round.secondTeamNomination;
            SuperOverTeamNomination teamTwoNomination =
                round.firstTeamNomination.teamId == data.teamTwoId ? round.firstTeamNomination : round.secondTeamNomination;

            data.teamOnePreviousBowlerId = teamOneNomination.bowlerId;
            data.teamTwoPreviousBowlerId = teamTwoNomination.bowlerId;
            data.teamOneSelectedBallId = teamOneNomination.selectedBallId;
            data.teamTwoSelectedBallId = teamTwoNomination.selectedBallId;
            data.teamOnePreviousBowlingEndId = teamOneNomination.bowlingEndId;
            data.teamTwoPreviousBowlingEndId = teamTwoNomination.bowlingEndId;

            SuperOverInningsResult teamOneInnings = round.firstBattingTeamId == data.teamOneId
                ? round.firstInnings : round.secondInnings;
            SuperOverInningsResult teamTwoInnings = round.firstBattingTeamId == data.teamTwoId
                ? round.firstInnings : round.secondInnings;
            AddDismissed(data.teamOneDismissedInSuperOvers, teamOneInnings.dismissedBatterIds);
            AddDismissed(data.teamTwoDismissedInSuperOvers, teamTwoInnings.dismissedBatterIds);
        }

        private static void AddDismissed(List<string> destination, List<string> source)
        {
            if (destination == null || source == null) return;
            foreach (string playerId in source)
                if (!string.IsNullOrWhiteSpace(playerId) && !destination.Contains(playerId))
                    destination.Add(playerId);
        }

        private bool WasDismissedInPreviousSuperOver(string teamId, string playerId)
        {
            List<string> dismissed = teamId == data.teamOneId
                ? data.teamOneDismissedInSuperOvers : data.teamTwoDismissedInSuperOvers;
            return dismissed.Contains(playerId);
        }

        private bool WasPreviousSuperOverBowler(string teamId, string playerId)
        {
            return teamId == data.teamOneId
                ? data.teamOnePreviousBowlerId == playerId
                : data.teamTwoPreviousBowlerId == playerId;
        }

        private string OtherTeam(string teamId) => teamId == data.teamOneId ? data.teamTwoId : data.teamOneId;

        private static List<string> ValidateRoster(IList<string> roster, string parameter)
        {
            if (roster == null || roster.Count < 3)
                throw new ArgumentException("Each team must provide at least three nominated match players.", parameter);
            var result = new List<string>();
            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in roster)
            {
                string normalized = id == null ? string.Empty : id.Trim();
                if (!string.IsNullOrWhiteSpace(normalized) && unique.Add(normalized)) result.Add(normalized);
            }
            if (result.Count < 3) throw new ArgumentException("Each match roster must contain at least three unique player IDs.", parameter);
            return result;
        }

        private static SuperOverTeamNomination Clone(SuperOverTeamNomination source)
        {
            if (source == null) return null;
            return new SuperOverTeamNomination
            {
                teamId = source.teamId,
                batterIds = source.batterIds == null ? new List<string>() : new List<string>(source.batterIds),
                bowlerId = source.bowlerId,
                selectedBallId = source.selectedBallId,
                bowlingEndId = source.bowlingEndId
            };
        }

        private static SuperOverInningsResult Clone(SuperOverInningsResult source)
        {
            if (source == null) return null;
            return new SuperOverInningsResult
            {
                battingTeamId = source.battingTeamId,
                bowlingTeamId = source.bowlingTeamId,
                bowlerId = source.bowlerId,
                runs = source.runs,
                wickets = source.wickets,
                legalBalls = source.legalBalls,
                unsuccessfulReviewsUsed = source.unsuccessfulReviewsUsed,
                isComplete = source.isComplete,
                completionReason = source.completionReason,
                dismissedBatterIds = source.dismissedBatterIds == null ? new List<string>() : new List<string>(source.dismissedBatterIds)
            };
        }

        private static SuperOverRoundSnapshot Clone(SuperOverRoundSnapshot source)
        {
            if (source == null) return null;
            return new SuperOverRoundSnapshot
            {
                roundNumber = source.roundNumber,
                firstBattingTeamId = source.firstBattingTeamId,
                secondBattingTeamId = source.secondBattingTeamId,
                firstTeamNomination = Clone(source.firstTeamNomination),
                secondTeamNomination = Clone(source.secondTeamNomination),
                firstInnings = Clone(source.firstInnings),
                secondInnings = Clone(source.secondInnings),
                winnerTeamId = source.winnerTeamId,
                isTied = source.isTied,
                isAbandoned = source.isAbandoned
            };
        }

        private static SuperOverSeriesSnapshot Clone(SuperOverSeriesSnapshot source)
        {
            if (source == null) return null;
            var copy = new SuperOverSeriesSnapshot
            {
                schemaVersion = source.schemaVersion,
                matchId = source.matchId,
                teamOneId = source.teamOneId,
                teamTwoId = source.teamTwoId,
                regulationSecondBattingTeamId = source.regulationSecondBattingTeamId,
                winnerTeamId = source.winnerTeamId,
                status = source.status,
                currentRoundNumber = source.currentRoundNumber,
                nextRoundFirstBattingTeamId = source.nextRoundFirstBattingTeamId,
                teamOnePreviousBowlerId = source.teamOnePreviousBowlerId,
                teamTwoPreviousBowlerId = source.teamTwoPreviousBowlerId,
                teamOneSelectedBallId = source.teamOneSelectedBallId,
                teamTwoSelectedBallId = source.teamTwoSelectedBallId,
                teamOnePreviousBowlingEndId = source.teamOnePreviousBowlingEndId,
                teamTwoPreviousBowlingEndId = source.teamTwoPreviousBowlingEndId
            };
            if (source.teamOneDismissedInSuperOvers != null)
                copy.teamOneDismissedInSuperOvers.AddRange(source.teamOneDismissedInSuperOvers);
            if (source.teamTwoDismissedInSuperOvers != null)
                copy.teamTwoDismissedInSuperOvers.AddRange(source.teamTwoDismissedInSuperOvers);
            if (source.rounds != null)
                foreach (var round in source.rounds) copy.rounds.Add(Clone(round));
            return copy;
        }
    }
}