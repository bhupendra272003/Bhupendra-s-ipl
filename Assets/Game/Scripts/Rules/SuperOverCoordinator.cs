using System;
using System.Collections.Generic;

namespace IPLLegends.Rules
{
    public enum SuperOverPhase
    {
        AwaitingNominations, FirstInnings, InningsBreak, SecondInnings,
        RoundTied, MatchDecided, AbandonedAsTie
    }

    [Serializable]
    public sealed class SuperOverRuleset
    {
        public string rulesetId = "ipl-super-over-2026";
        public int legalBallsPerInnings = 6;
        public int maxWicketsPerInnings = 2;
        public int battersToNominate = 3;
        public int unsuccessfulReviewsPerInnings = 1;
        public bool repeatUntilWinner = true;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(rulesetId) || legalBallsPerInnings != 6 ||
                maxWicketsPerInnings != 2 || battersToNominate != 3 ||
                unsuccessfulReviewsPerInnings < 0)
                throw new InvalidOperationException("The Super Over ruleset contains unsupported or invalid limits.");
        }
    }

    [Serializable]
    public sealed class SuperOverTeamNomination
    {
        public string teamId;
        public List<string> batterIds = new List<string>();
        public string bowlerId;
        public string selectedBallId;
        public string bowlingEndId;
    }

    [Serializable]
    public sealed class SuperOverInningsSnapshot
    {
        public string battingTeamId;
        public string bowlingTeamId;
        public string strikerId;
        public string nonStrikerId;
        public int runs;
        public int wickets;
        public int legalBalls;
        public int target;
        public int unsuccessfulReviewsUsed;
        public bool isComplete;
        public string completionReason;
        public List<string> dismissedPlayerIds = new List<string>();
    }

    [Serializable]
    public sealed class SuperOverRoundSnapshot
    {
        public int roundNumber;
        public string firstBattingTeamId;
        public string secondBattingTeamId;
        public int firstInningsRuns;
        public int firstInningsWickets;
        public int firstInningsLegalBalls;
        public int secondInningsRuns;
        public int secondInningsWickets;
        public int secondInningsLegalBalls;
        public bool isTied;
        public bool isAbandoned;
        public string winnerTeamId;
        public string firstTeamBallId;
        public string secondTeamBallId;
        public string firstTeamBowlingEndId;
        public string secondTeamBowlingEndId;
    }

    /// <summary>
    /// Deterministic IPL-style Super Over tie-break engine. It accepts umpire-adjudicated outcomes;
    /// ball physics and scene animation remain owned by the match layer.
    /// </summary>
    public sealed class SuperOverCoordinator
    {
        private sealed class InningsState
        {
            public string battingTeamId;
            public string bowlingTeamId;
            public int runs;
            public int wickets;
            public int legalBalls;
            public int target;
            public int unsuccessfulReviewsUsed;
            public bool complete;
            public string completionReason = string.Empty;
            public int vacantBatterSlot = -1;
            public readonly List<string> activeBatters = new List<string>();
            public readonly List<string> dismissed = new List<string>();
        }

        private readonly string teamOneId;
        private readonly string teamTwoId;
        private readonly string regulationFirstBattingTeamId;
        private readonly Dictionary<string, HashSet<string>> nominatedPlayers =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        private readonly Dictionary<string, HashSet<string>> dismissedInSuperOvers =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        private readonly Dictionary<string, SuperOverTeamNomination> previousNominations =
            new Dictionary<string, SuperOverTeamNomination>(StringComparer.Ordinal);
        private readonly Dictionary<string, SuperOverTeamNomination> currentNominations =
            new Dictionary<string, SuperOverTeamNomination>(StringComparer.Ordinal);
        private readonly List<SuperOverRoundSnapshot> rounds = new List<SuperOverRoundSnapshot>();
        private readonly SuperOverRuleset rules;
        private InningsState innings;
        private SuperOverRoundSnapshot currentRound;
        private int roundNumber = 1;

        public SuperOverPhase Phase { get; private set; } = SuperOverPhase.AwaitingNominations;
        public string WinnerTeamId { get; private set; }
        public int RoundsPlayed => rounds.Count;
        public int CurrentRoundNumber => roundNumber;
        public IReadOnlyList<SuperOverRoundSnapshot> Rounds => CloneRounds();
        public SuperOverInningsSnapshot CurrentInnings => innings == null ? null : Snapshot(innings);
        public string FirstBattingTeamId { get; private set; }
        public string SecondBattingTeamId { get; private set; }
        public string CurrentStrikerId => innings != null && innings.activeBatters.Count > 0 ? innings.activeBatters[0] : null;
        public string CurrentNonStrikerId => innings != null && innings.activeBatters.Count > 1 ? innings.activeBatters[1] : null;
        public int UnsuccessfulReviewsUsed => innings == null ? 0 : innings.unsuccessfulReviewsUsed;

        public SuperOverCoordinator(string teamOneId, string teamTwoId, string regulationFirstBattingTeamId,
            IList<string> teamOneNominatedPlayers, IList<string> teamTwoNominatedPlayers,
            SuperOverRuleset ruleset = null)
        {
            if (string.IsNullOrWhiteSpace(teamOneId) || string.IsNullOrWhiteSpace(teamTwoId) ||
                teamOneId.Trim() == teamTwoId.Trim())
                throw new ArgumentException("Two different team IDs are required.");
            this.teamOneId = teamOneId.Trim();
            this.teamTwoId = teamTwoId.Trim();
            string first = regulationFirstBattingTeamId == null ? string.Empty : regulationFirstBattingTeamId.Trim();
            if (first != this.teamOneId && first != this.teamTwoId)
                throw new ArgumentException("The regulation first-batting team must be one of the match teams.", nameof(regulationFirstBattingTeamId));

            regulationFirstBattingTeamId = first;
            rules = ruleset ?? new SuperOverRuleset();
            rules.Validate();
            AddRoster(this.teamOneId, teamOneNominatedPlayers);
            AddRoster(this.teamTwoId, teamTwoNominatedPlayers);
            // IPL Appendix F: the team batting second in the regulation match bats first in Super Over 1.
            FirstBattingTeamId = Other(first);
            SecondBattingTeamId = first;
        }

        public void SetNomination(SuperOverTeamNomination nomination)
        {
            if (Phase != SuperOverPhase.AwaitingNominations)
                throw new InvalidOperationException("Team nominations can only be changed before a Super Over round starts.");
            if (nomination == null || (nomination.teamId != FirstBattingTeamId && nomination.teamId != SecondBattingTeamId))
                throw new ArgumentException("Nomination team must belong to the current Super Over.", nameof(nomination));
            ValidateNomination(nomination);
            currentNominations[nomination.teamId] = Clone(nomination);
        }

        public void StartRound()
        {
            if (Phase != SuperOverPhase.AwaitingNominations)
                throw new InvalidOperationException("The Super Over is not waiting for nominations.");
            if (!currentNominations.ContainsKey(FirstBattingTeamId) ||
                !currentNominations.ContainsKey(SecondBattingTeamId))
                throw new InvalidOperationException("Both teams must submit valid Super Over nominations.");

            currentRound = new SuperOverRoundSnapshot
            {
                roundNumber = roundNumber,
                firstBattingTeamId = FirstBattingTeamId,
                secondBattingTeamId = SecondBattingTeamId,
                firstTeamBallId = currentNominations[teamOneId].selectedBallId,
                secondTeamBallId = currentNominations[teamTwoId].selectedBallId,
                firstTeamBowlingEndId = currentNominations[teamOneId].bowlingEndId,
                secondTeamBowlingEndId = currentNominations[teamTwoId].bowlingEndId
            };
            innings = NewInnings(FirstBattingTeamId, SecondBattingTeamId, 0);
            Phase = SuperOverPhase.FirstInnings;
        }

        public SuperOverInningsSnapshot RecordDelivery(DeliveryOutcome outcome, int strikeChangingRuns = -1)
        {
            if (Phase != SuperOverPhase.FirstInnings && Phase != SuperOverPhase.SecondInnings)
                throw new InvalidOperationException("The Super Over is not accepting deliveries.");
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            if (innings.complete) throw new InvalidOperationException("This Super Over innings is already complete.");
            if (innings.activeBatters.Count != 2)
                throw new InvalidOperationException("Select the next nominated batter before the next delivery.");
            outcome.Validate();
            if (strikeChangingRuns < -1 || strikeChangingRuns > outcome.TotalRuns)
                throw new ArgumentOutOfRangeException(nameof(strikeChangingRuns),
                    "Strike-changing runs must be -1 (derive) or between zero and the delivery total.");

            SuperOverTeamNomination batting = currentNominations[innings.battingTeamId];
            SuperOverTeamNomination fielding = currentNominations[innings.bowlingTeamId];
            if (outcome.strikerId != innings.activeBatters[0])
                throw new InvalidOperationException("The striker must match the active Super Over striker.");
            if (outcome.bowlerId != fielding.bowlerId)
                throw new InvalidOperationException("The delivery bowler does not match the nominated Super Over bowler.");
            if (outcome.isWicket && !innings.activeBatters.Contains(outcome.dismissedPlayerId))
                throw new InvalidOperationException("The dismissed player must be one of the two active batters.");
            if (outcome.isWicket && dismissedInSuperOvers[innings.battingTeamId].Contains(outcome.dismissedPlayerId))
                throw new InvalidOperationException("A batter dismissed in an earlier Super Over cannot bat again.");

            innings.runs += outcome.TotalRuns;
            if (outcome.IsLegalBall) innings.legalBalls++;

            int runsForStrike = strikeChangingRuns >= 0 ? strikeChangingRuns :
                outcome.batterRuns + ((outcome.extraType == ExtraType.Bye || outcome.extraType == ExtraType.LegBye)
                    ? outcome.extraRuns : 0);
            if ((runsForStrike & 1) == 1) SwapActiveBatters();

            if (outcome.isWicket)
            {
                int dismissedSlot = innings.activeBatters.IndexOf(outcome.dismissedPlayerId);
                innings.activeBatters.RemoveAt(dismissedSlot);
                innings.vacantBatterSlot = dismissedSlot;
                innings.wickets++;
                innings.dismissed.Add(outcome.dismissedPlayerId);
                dismissedInSuperOvers[innings.battingTeamId].Add(outcome.dismissedPlayerId);
            }

            if (innings.target > 0 && innings.runs >= innings.target)
                CompleteInnings("Target reached");
            else if (innings.wickets >= rules.maxWicketsPerInnings)
                CompleteInnings("Two wickets lost");
            else if (innings.legalBalls >= rules.legalBallsPerInnings)
                CompleteInnings("Six legal balls completed");

            if (innings.complete) CompletePhaseAfterInnings();
            return Snapshot(innings);
        }

        public bool RegisterUnsuccessfulReview()
        {
            if ((Phase != SuperOverPhase.FirstInnings && Phase != SuperOverPhase.SecondInnings) ||
                innings == null || innings.complete) return false;
            if (innings.unsuccessfulReviewsUsed >= rules.unsuccessfulReviewsPerInnings) return false;
            innings.unsuccessfulReviewsUsed++;
            return true;
        }

        public void SetNextBatter(string playerId)
        {
            if ((Phase != SuperOverPhase.FirstInnings && Phase != SuperOverPhase.SecondInnings) ||
                innings == null || innings.complete || innings.vacantBatterSlot < 0 ||
                innings.activeBatters.Count != 1)
                throw new InvalidOperationException("A replacement batter is not currently required.");
            SuperOverTeamNomination batting = currentNominations[innings.battingTeamId];
            if (string.IsNullOrWhiteSpace(playerId) || !batting.batterIds.Contains(playerId) ||
                innings.activeBatters.Contains(playerId) || innings.dismissed.Contains(playerId) ||
                dismissedInSuperOvers[innings.battingTeamId].Contains(playerId))
                throw new ArgumentException("Choose an unused nominated batter who is eligible to bat.", nameof(playerId));
            innings.activeBatters.Insert(innings.vacantBatterSlot, playerId);
            innings.vacantBatterSlot = -1;
        }

        public void StartSecondInnings()
        {
            if (Phase != SuperOverPhase.InningsBreak)
                throw new InvalidOperationException("The first Super Over innings must finish before the chase begins.");
            innings = NewInnings(SecondBattingTeamId, FirstBattingTeamId, checked(currentRound.firstInningsRuns + 1));
            Phase = SuperOverPhase.SecondInnings;
        }

        public void BeginNextRound()
        {
            if (Phase != SuperOverPhase.RoundTied)
                throw new InvalidOperationException("Only a tied Super Over can start another round.");
            if (!rules.repeatUntilWinner)
                throw new InvalidOperationException("This Super Over ruleset does not allow repeated rounds.");

            string nextFirst = SecondBattingTeamId;
            string nextSecond = FirstBattingTeamId;
            FirstBattingTeamId = nextFirst;
            SecondBattingTeamId = nextSecond;
            previousNominations.Clear();
            foreach (var pair in currentNominations)
                previousNominations[pair.Key] = Clone(pair.Value);
            currentNominations.Clear();
            roundNumber++;
            currentRound = null;
            innings = null;
            Phase = SuperOverPhase.AwaitingNominations;
        }

        public void AbandonAsTie()
        {
            if (Phase == SuperOverPhase.MatchDecided || Phase == SuperOverPhase.AbandonedAsTie)
                throw new InvalidOperationException("The Super Over sequence has already ended.");
            if (currentRound != null &&
                (rounds.Count == 0 || rounds[rounds.Count - 1].roundNumber != currentRound.roundNumber))
            {
                if (innings != null)
                {
                    if (Phase == SuperOverPhase.FirstInnings)
                    {
                        currentRound.firstInningsRuns = innings.runs;
                        currentRound.firstInningsWickets = innings.wickets;
                        currentRound.firstInningsLegalBalls = innings.legalBalls;
                    }
                    else if (Phase == SuperOverPhase.SecondInnings)
                    {
                        currentRound.secondInningsRuns = innings.runs;
                        currentRound.secondInningsWickets = innings.wickets;
                        currentRound.secondInningsLegalBalls = innings.legalBalls;
                    }
                    innings.complete = true;
                    innings.completionReason = "Super Over abandoned";
                }
                currentRound.isAbandoned = true;
                rounds.Add(Clone(currentRound));
            }
            Phase = SuperOverPhase.AbandonedAsTie;
        }

        /// <summary>Applies the Super Over outcome to an already-completed tied regulation match result.</summary>
        public MatchResult ApplyToMatchResult(MatchResult tiedMatchResult)
        {
            if (tiedMatchResult == null) throw new ArgumentNullException(nameof(tiedMatchResult));
            if (tiedMatchResult.firstInningsRuns != tiedMatchResult.secondInningsRuns ||
                tiedMatchResult.resultType != MatchResultType.Tie ||
                !string.IsNullOrWhiteSpace(tiedMatchResult.winnerTeamId))
                throw new ArgumentException("A Super Over can only resolve an unresolved tied regulation match.", nameof(tiedMatchResult));
            if (tiedMatchResult.firstBattingTeamId != regulationFirstBattingTeamId ||
                tiedMatchResult.secondBattingTeamId != Other(regulationFirstBattingTeamId))
                throw new ArgumentException("The tied match result batting order does not match this Super Over.", nameof(tiedMatchResult));
            if (Phase != SuperOverPhase.MatchDecided && Phase != SuperOverPhase.AbandonedAsTie)
                throw new InvalidOperationException("The Super Over sequence has not finished.");
            tiedMatchResult.superOversPlayed = rounds.Count;
            tiedMatchResult.superOverAbandoned = Phase == SuperOverPhase.AbandonedAsTie;
            tiedMatchResult.winnerTeamId = WinnerTeamId;
            tiedMatchResult.resultType = Phase == SuperOverPhase.MatchDecided
                ? MatchResultType.SuperOverWinner : MatchResultType.Tie;
            return tiedMatchResult;
        }

        private void ValidateNomination(SuperOverTeamNomination nomination)
        {
            if (string.IsNullOrWhiteSpace(nomination.teamId) || nomination.batterIds == null ||
                nomination.batterIds.Count != rules.battersToNominate ||
                string.IsNullOrWhiteSpace(nomination.bowlerId) ||
                string.IsNullOrWhiteSpace(nomination.selectedBallId) ||
                string.IsNullOrWhiteSpace(nomination.bowlingEndId))
                throw new ArgumentException("Nominate exactly three batters, one bowler, a selected ball and a bowling end.");

            var unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (string batterId in nomination.batterIds)
            {
                if (string.IsNullOrWhiteSpace(batterId) || !unique.Add(batterId))
                    throw new ArgumentException("Super Over batter nominations must be non-empty and unique.");
                if (!nominatedPlayers[nomination.teamId].Contains(batterId))
                    throw new ArgumentException("Only players nominated for the match may participate in the Super Over.");
                if (dismissedInSuperOvers[nomination.teamId].Contains(batterId))
                    throw new ArgumentException("A batter dismissed in a previous Super Over is ineligible for the next one.");
            }
            if (!nominatedPlayers[nomination.teamId].Contains(nomination.bowlerId))
                throw new ArgumentException("Only players nominated for the match may bowl the Super Over.");
            SuperOverTeamNomination previous;
            if (previousNominations.TryGetValue(nomination.teamId, out previous))
            {
                if (nomination.bowlerId == previous.bowlerId)
                    throw new ArgumentException("A bowler who bowled the previous Super Over cannot bowl the next one.");
                if (nomination.selectedBallId != previous.selectedBallId)
                    throw new ArgumentException("Each team must reuse the ball it selected in the previous Super Over.");
                if (nomination.bowlingEndId == previous.bowlingEndId)
                    throw new ArgumentException("The fielding team must bowl the next Super Over from the opposite end.");
            }
        }

        private void AddRoster(string teamId, IList<string> players)
        {
            if (players == null || players.Count < rules.battersToNominate)
                throw new ArgumentException("Each team needs at least three nominated match players.");
            var set = new HashSet<string>(StringComparer.Ordinal);
            foreach (string player in players)
                if (string.IsNullOrWhiteSpace(player) || !set.Add(player))
                    throw new ArgumentException("Match-nominated player IDs must be non-empty and unique.");
            nominatedPlayers.Add(teamId, set);
            dismissedInSuperOvers.Add(teamId, new HashSet<string>(StringComparer.Ordinal));
        }

        private InningsState NewInnings(string battingTeam, string bowlingTeam, int target)
        {
            var nomination = currentNominations[battingTeam];
            var state = new InningsState { battingTeamId = battingTeam, bowlingTeamId = bowlingTeam, target = target };
            state.activeBatters.Add(nomination.batterIds[0]);
            state.activeBatters.Add(nomination.batterIds[1]);
            return state;
        }

        private void CompleteInnings(string reason)
        {
            innings.complete = true;
            innings.completionReason = reason;
        }

        private void CompletePhaseAfterInnings()
        {
            if (Phase == SuperOverPhase.FirstInnings)
            {
                currentRound.firstInningsRuns = innings.runs;
                currentRound.firstInningsWickets = innings.wickets;
                currentRound.firstInningsLegalBalls = innings.legalBalls;
                Phase = SuperOverPhase.InningsBreak;
                return;
            }

            currentRound.secondInningsRuns = innings.runs;
            currentRound.secondInningsWickets = innings.wickets;
            currentRound.secondInningsLegalBalls = innings.legalBalls;
            string first = currentRound.firstBattingTeamId;
            string second = currentRound.secondBattingTeamId;
            if (innings.runs > currentRound.firstInningsRuns)
            {
                WinnerTeamId = second;
                currentRound.winnerTeamId = second;
                Phase = SuperOverPhase.MatchDecided;
            }
            else if (innings.runs < currentRound.firstInningsRuns)
            {
                WinnerTeamId = first;
                currentRound.winnerTeamId = first;
                Phase = SuperOverPhase.MatchDecided;
            }
            else
            {
                currentRound.isTied = true;
                Phase = SuperOverPhase.RoundTied;
            }
            rounds.Add(Clone(currentRound));
        }

        private void SwapActiveBatters()
        {
            if (innings.activeBatters.Count != 2) return;
            string first = innings.activeBatters[0];
            innings.activeBatters[0] = innings.activeBatters[1];
            innings.activeBatters[1] = first;
        }

        private string Other(string teamId) => teamId == teamOneId ? teamTwoId : teamOneId;

        private static SuperOverInningsSnapshot Snapshot(InningsState state)
        {
            var result = new SuperOverInningsSnapshot
            {
                battingTeamId = state.battingTeamId,
                bowlingTeamId = state.bowlingTeamId,
                strikerId = state.activeBatters.Count > 0 ? state.activeBatters[0] : string.Empty,
                nonStrikerId = state.activeBatters.Count > 1 ? state.activeBatters[1] : string.Empty,
                runs = state.runs,
                wickets = state.wickets,
                legalBalls = state.legalBalls,
                target = state.target,
                unsuccessfulReviewsUsed = state.unsuccessfulReviewsUsed,
                isComplete = state.complete,
                completionReason = state.completionReason
            };
            result.dismissedPlayerIds.AddRange(state.dismissed);
            return result;
        }

        private List<SuperOverRoundSnapshot> CloneRounds()
        {
            var result = new List<SuperOverRoundSnapshot>();
            foreach (var round in rounds) result.Add(Clone(round));
            return result;
        }

        private static SuperOverTeamNomination Clone(SuperOverTeamNomination source)
        {
            var result = new SuperOverTeamNomination
            {
                teamId = source.teamId,
                bowlerId = source.bowlerId,
                selectedBallId = source.selectedBallId,
                bowlingEndId = source.bowlingEndId
            };
            if (source.batterIds != null) result.batterIds.AddRange(source.batterIds);
            return result;
        }

        private static SuperOverRoundSnapshot Clone(SuperOverRoundSnapshot source)
        {
            return new SuperOverRoundSnapshot
            {
                roundNumber = source.roundNumber,
                firstBattingTeamId = source.firstBattingTeamId,
                secondBattingTeamId = source.secondBattingTeamId,
                firstInningsRuns = source.firstInningsRuns,
                firstInningsWickets = source.firstInningsWickets,
                firstInningsLegalBalls = source.firstInningsLegalBalls,
                secondInningsRuns = source.secondInningsRuns,
                secondInningsWickets = source.secondInningsWickets,
                secondInningsLegalBalls = source.secondInningsLegalBalls,
                isTied = source.isTied,
                isAbandoned = source.isAbandoned,
                winnerTeamId = source.winnerTeamId,
                firstTeamBallId = source.firstTeamBallId,
                secondTeamBallId = source.secondTeamBallId,
                firstTeamBowlingEndId = source.firstTeamBowlingEndId,
                secondTeamBowlingEndId = source.secondTeamBowlingEndId
            };
        }
    }
}