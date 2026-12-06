using System;
using UnityEngine;
using IPLLegends.Rules;
using IPLLegends.Players;

namespace IPLLegends.Presentation
{
    /// <summary>
    /// Bridges bowling launch, batting contact, fielding chase, umpire adjudication,
    /// authoritative innings scoring and HUD presentation.
    /// Physics contact never awards runs or wickets by itself.
    /// </summary>
    public sealed class MatchFlowCoordinator : MonoBehaviour
    {
        [Header("Match setup")]
        [SerializeField] private int inningsOvers = 20;
        [SerializeField] private string matchId = "match_01";
        [SerializeField, Min(0)] private int targetRuns;
        [SerializeField] private string battingTeam = "HOME";
        [SerializeField] private string bowlingTeam = "AWAY";
        [SerializeField] private string strikerId = "batter_01";
        [SerializeField] private string nonStrikerId = "batter_02";
        [SerializeField] private string bowlerId = "bowler_01";
        [SerializeField] private string strikerName = "Striker";
        [SerializeField] private string nonStrikerName = "Non-striker";
        [SerializeField] private string bowlerName = "Bowler";

        [Header("Scene references")]
        [SerializeField] private BowlingDeliveryLaunchController bowlingLauncher;
        [SerializeField] private BattingContactController battingContact;
        [SerializeField] private MatchInputRouter inputRouter;
        [SerializeField] private MatchHudPresenter hudPresenter;
        [SerializeField] private MatchCommentaryPresenter commentaryPresenter;
        [SerializeField] private Transform ballTarget;
        [SerializeField] private FielderChaseController[] fielders;

        private InningsScoringEngine scoring;
        private readonly PlayerPerformanceLedger performanceLedger = new PlayerPerformanceLedger();
        private readonly MatchFlowStateMachine flow = new MatchFlowStateMachine();
        private bool runIntent;
        private bool pendingBatterChange;
        private bool pendingBowlerChange;
        private bool strikerSlotEmpty;
        private int partnershipRuns;
        private int partnershipLegalBalls;
        private int currentOverRuns;
        private int currentOverWickets;
        private int currentOverLegalBalls;
        private string lastStatus = "Ready";

        public MatchFlowState State => flow.State;
        public InningsSnapshot Score => scoring != null ? scoring.Snapshot : default;
        public PlayerPerformanceLedger Performance => performanceLedger;
        public bool RunIntent => runIntent;
        public event Action<MatchFlowState> StateChanged;
        public event Action<InningsSnapshot> ScoreUpdated;
        public event Action<DeliveryOutcome> DeliveryScored;
        public event Action<PlayerRecord, string> PlayerIdentityReplaced;

        private void Awake()
        {
            if (inningsOvers != 5 && inningsOvers != 10 && inningsOvers != 20) inningsOvers = 20;
            scoring = new InningsScoringEngine(inningsOvers, 10, targetRuns);
            performanceLedger.BeginMatch(string.IsNullOrWhiteSpace(matchId) ? "match_01" : matchId);
            performanceLedger.RegisterBatterParticipation(strikerId, battingTeam);
            performanceLedger.RegisterBatterParticipation(nonStrikerId, battingTeam);
            performanceLedger.RegisterPlayerDisplayName(strikerId, battingTeam, strikerName);
            performanceLedger.RegisterPlayerDisplayName(nonStrikerId, battingTeam, nonStrikerName);
            performanceLedger.RegisterPlayerDisplayName(bowlerId, bowlingTeam, bowlerName);
            scoring.ScoreChanged += HandleScoreChanged;
            scoring.InningsCompleted += HandleInningsCompleted;
            RenderHud();
        }

        private void OnEnable()
        {
            if (bowlingLauncher != null)
            {
                bowlingLauncher.DeliveryLaunched += HandleDeliveryLaunched;
                bowlingLauncher.BallSettled += HandleBallSettled;
            }
            if (battingContact != null) battingContact.ShotContactResolved += HandleShotContact;
            if (inputRouter != null)
            {
                inputRouter.RunIntentChanged += HandleRunIntent;
                inputRouter.DeliveryRequested += HandleDeliveryRequested;
            }
        }

        private void OnDisable()
        {
            if (bowlingLauncher != null)
            {
                bowlingLauncher.DeliveryLaunched -= HandleDeliveryLaunched;
                bowlingLauncher.BallSettled -= HandleBallSettled;
            }
            if (battingContact != null) battingContact.ShotContactResolved -= HandleShotContact;
            if (inputRouter != null)
            {
                inputRouter.RunIntentChanged -= HandleRunIntent;
                inputRouter.DeliveryRequested -= HandleDeliveryRequested;
            }
        }

        public bool TryStartDelivery(BowlingDeliveryCommand command)
        {
            if (command == null || scoring == null || scoring.Snapshot.isComplete) return false;
            if (pendingBatterChange || pendingBowlerChange || flow.State != MatchFlowState.ReadyForDelivery) return false;
            if (string.IsNullOrWhiteSpace(strikerId) || string.IsNullOrWhiteSpace(nonStrikerId) ||
                string.IsNullOrWhiteSpace(bowlerId) || bowlingLauncher == null) return false;
            if (!BowlingRules.CanStartOver(inningsOvers, scoring.GetBowlerLegalBalls(bowlerId) / 6)) return false;
            if (!flow.TryStartDelivery()) return false;

            if (!bowlingLauncher.TryLaunch(command))
            {
                flow.CancelUnlaunchedDelivery();
                lastStatus = "Unable to launch — check ball setup";
                RenderHud();
                SetState(flow.State);
                return false;
            }
            runIntent = false;
            if (inputRouter != null) inputRouter.SetBattingTurn(true);
            SetState(flow.State);
            return true;
        }

        /// <summary>Submit umpire/AI evidence only after BallSettled has fired.</summary>
        public InningsSnapshot SubmitAdjudication(DeliveryAdjudicationInput evidence)
        {
            if (flow.State != MatchFlowState.AwaitingAdjudication)
                throw new InvalidOperationException("Wait until the ball has settled before adjudicating.");
            if (evidence == null) throw new ArgumentNullException(nameof(evidence));
            if (evidence.strikerId != strikerId || evidence.bowlerId != bowlerId)
                throw new InvalidOperationException("Evidence player IDs must match the active striker and bowler.");
            if (evidence.isWicket && evidence.dismissedPlayerId != strikerId && evidence.dismissedPlayerId != nonStrikerId)
                throw new InvalidOperationException("The dismissed player must be one of the two active batters.");

            InningsSnapshot before = scoring.Snapshot;
            string commentaryStrikerId = strikerId;
            string commentaryStrikerName = evidence.isWicket && evidence.dismissedPlayerId == nonStrikerId
                ? nonStrikerName : strikerName;
            string commentaryBowlerName = bowlerName;
            int previousBatterRuns = scoring.GetBatterRuns(commentaryStrikerId);
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(evidence);
            InningsSnapshot snapshot = scoring.RegisterDelivery(outcome);
            performanceLedger.RegisterDelivery(outcome, battingTeam, bowlingTeam);
            int previousPartnershipRuns = partnershipRuns;
            partnershipRuns += outcome.TotalRuns;
            currentOverRuns += outcome.TotalRuns;
            if (outcome.IsLegalBall)
            {
                partnershipLegalBalls++;
                currentOverLegalBalls++;
            }
            if (outcome.isWicket) currentOverWickets++;
            bool overEnded = OverProgress.HasOverCompleted(before.legalBalls, snapshot.legalBalls);
            bool overComplete = !snapshot.isComplete && overEnded;
            bool batterChange = outcome.isWicket && !snapshot.isComplete;

            bool dismissedWasStriker = outcome.isWicket && outcome.dismissedPlayerId == strikerId;
            bool oddRunRotation = (GetStrikeChangingRuns(evidence, outcome) & 1) == 1;
            if (oddRunRotation) SwapStrike();
            if (overComplete) SwapStrike();

            pendingBatterChange = batterChange;
            pendingBowlerChange = overComplete;
            if (batterChange)
            {
                bool dismissedNowInStrikerSlot = dismissedWasStriker ^ oddRunRotation ^ overComplete;
                if (dismissedNowInStrikerSlot)
                {
                    strikerId = string.Empty;
                    strikerName = "Select batter";
                    strikerSlotEmpty = true;
                }
                else
                {
                    nonStrikerId = string.Empty;
                    nonStrikerName = "Select batter";
                    strikerSlotEmpty = false;
                }
            }

            if (snapshot.isComplete) performanceLedger.EndInnings(strikerId, nonStrikerId);
            flow.MarkDeliveryScored(snapshot.isComplete, overComplete, batterChange);
            lastStatus = snapshot.isComplete ? snapshot.completionReason :
                batterChange && overComplete ? "Select batter, then change bowler" :
                batterChange ? "Select replacement batter" :
                overComplete ? "Over complete — change bowler" : "Ready";

            if (commentaryPresenter != null)
            {
                var commentaryContext = new MatchCommentaryContext
                {
                    strikerName = commentaryStrikerName,
                    bowlerName = commentaryBowlerName,
                    runs = snapshot.runs,
                    wickets = snapshot.wickets,
                    legalBalls = snapshot.legalBalls,
                    totalOvers = snapshot.totalOvers,
                    target = snapshot.target,
                    inningsComplete = snapshot.isComplete,
                    completionReason = snapshot.completionReason,
                    previousTeamRuns = before.runs,
                    previousBatterRuns = previousBatterRuns,
                    batterRuns = scoring.GetBatterRuns(commentaryStrikerId),
                    batterBalls = scoring.GetBatterBalls(commentaryStrikerId),
                    previousPartnershipRuns = previousPartnershipRuns,
                    partnershipRuns = partnershipRuns,
                    partnershipBalls = partnershipLegalBalls,
                    partnershipEnded = outcome.isWicket,
                    endedPartnershipRuns = outcome.isWicket ? partnershipRuns : 0,
                    endedPartnershipBalls = outcome.isWicket ? partnershipLegalBalls : 0,
                    overCompleted = overEnded,
                    overRuns = currentOverRuns,
                    overWickets = currentOverWickets,
                    overLegalBalls = currentOverLegalBalls
                };
                commentaryPresenter.Present(outcome, commentaryContext,
                    MatchCommentaryEngine.BuildMatchEvents(commentaryContext));
            }

            if (outcome.isWicket)
            {
                partnershipRuns = 0;
                partnershipLegalBalls = 0;
            }
            if (overEnded)
            {
                currentOverRuns = 0;
                currentOverWickets = 0;
                currentOverLegalBalls = 0;
            }

            if (battingContact != null) battingContact.ClearPendingShot();
            if (bowlingLauncher != null && !snapshot.isComplete) bowlingLauncher.ResetBall();
            runIntent = false;
            DeliveryScored?.Invoke(outcome);
            RenderHud();
            SetState(flow.State);
            return snapshot;
        }

        public bool SetNextBatter(string playerId, string displayName)
        {
            if (!pendingBatterChange || string.IsNullOrWhiteSpace(playerId) ||
                playerId == strikerId || playerId == nonStrikerId) return false;
            if (strikerSlotEmpty) { strikerId = playerId; strikerName = displayName; }
            else { nonStrikerId = playerId; nonStrikerName = displayName; }
            performanceLedger.RegisterBatterParticipation(playerId, battingTeam);
            performanceLedger.RegisterPlayerDisplayName(playerId, battingTeam, displayName);
            strikerSlotEmpty = false;
            pendingBatterChange = false;
            if (!flow.CompleteBatterChange()) return false;
            lastStatus = pendingBowlerChange ? "Change bowler" : "Ready";
            RenderHud(); SetState(flow.State);
            return true;
        }

        public bool SetNextBowler(string playerId, string displayName)
        {
            if (!pendingBowlerChange || string.IsNullOrWhiteSpace(playerId) || playerId == bowlerId) return false;
            if (!BowlingRules.CanStartOver(inningsOvers, scoring.GetBowlerLegalBalls(playerId) / 6)) return false;
            bowlerId = playerId; bowlerName = displayName;
            performanceLedger.RegisterPlayerDisplayName(playerId, bowlingTeam, displayName);
            pendingBowlerChange = false;
            if (!flow.CompleteBowlerChange()) return false;
            lastStatus = "Ready";
            RenderHud(); SetState(flow.State);
            return true;
        }

        /// <summary>Preflight for an Impact Player replacement before the rules service mutates team state.</summary>
        public bool CanApplyImpactPlayerReplacement(PlayerRecord incoming, string outgoingPlayerId,
            ImpactPlayerDecision decision)
        {
            if (incoming == null || string.IsNullOrWhiteSpace(incoming.playerId) ||
                string.IsNullOrWhiteSpace(outgoingPlayerId) || decision == null || !decision.isAllowed)
                return false;

            if (flow.State == MatchFlowState.BallInFlight ||
                flow.State == MatchFlowState.AwaitingAdjudication ||
                flow.State == MatchFlowState.InningsComplete)
                return false;

            bool replacesActiveBatter = outgoingPlayerId == strikerId || outgoingPlayerId == nonStrikerId;
            if (replacesActiveBatter && !decision.canBatInCurrentInnings)
                return false;

            if (outgoingPlayerId == bowlerId)
            {
                if (!decision.canBowlInCurrentInnings) return false;
                // A replacement bowler may take over only at an over boundary, never midway through an over.
                if (scoring == null || scoring.Snapshot.legalBalls % 6 != 0) return false;
            }
            return true;
        }

        /// <summary>
        /// Updates active batter/bowler identities where applicable and notifies fielding/animation owners.
        /// The caller must first pass CanApplyImpactPlayerReplacement.
        /// </summary>
        public bool ApplyImpactPlayerReplacement(PlayerRecord incoming, string outgoingPlayerId,
            ImpactPlayerDecision decision)
        {
            if (!CanApplyImpactPlayerReplacement(incoming, outgoingPlayerId, decision))
                return false;

            if (outgoingPlayerId == strikerId)
            {
                performanceLedger.RemoveBatterParticipation(strikerId, battingTeam);
                strikerId = incoming.playerId;
                strikerName = string.IsNullOrWhiteSpace(incoming.displayName) ? incoming.playerId : incoming.displayName;
                performanceLedger.RegisterBatterParticipation(strikerId, battingTeam);
                performanceLedger.RegisterPlayerDisplayName(strikerId, battingTeam, strikerName);
            }
            else if (outgoingPlayerId == nonStrikerId)
            {
                performanceLedger.RemoveBatterParticipation(nonStrikerId, battingTeam);
                nonStrikerId = incoming.playerId;
                nonStrikerName = string.IsNullOrWhiteSpace(incoming.displayName) ? incoming.playerId : incoming.displayName;
                performanceLedger.RegisterBatterParticipation(nonStrikerId, battingTeam);
                performanceLedger.RegisterPlayerDisplayName(nonStrikerId, battingTeam, nonStrikerName);
            }

            if (outgoingPlayerId == bowlerId)
            {
                bowlerId = incoming.playerId;
                bowlerName = string.IsNullOrWhiteSpace(incoming.displayName) ? incoming.playerId : incoming.displayName;
                performanceLedger.RegisterPlayerDisplayName(bowlerId, bowlingTeam, bowlerName);
                if (pendingBowlerChange)
                {
                    pendingBowlerChange = false;
                    flow.CompleteBowlerChange();
                }
            }

            PlayerIdentityReplaced?.Invoke(incoming, outgoingPlayerId);
            lastStatus = "Impact Player active — lineup references refreshed";
            RenderHud();
            return true;
        }

        private void HandleDeliveryRequested(BowlingDeliveryCommand command) => TryStartDelivery(command);

        private void HandleDeliveryLaunched(BowlingDeliveryCommand command)
        {
            if (flow.State != MatchFlowState.BallInFlight) return;
            runIntent = false;
            if (inputRouter != null) inputRouter.SetBattingTurn(true);
            for (int i = 0; fielders != null && i < fielders.Length; i++)
                if (fielders[i] != null && ballTarget != null) fielders[i].SetTarget(ballTarget);
            lastStatus = "Ball in play";
            RenderHud();
            SetState(flow.State);
        }

        private void HandleBallSettled(Vector3 position)
        {
            if (!flow.MarkBallSettled()) return;
            runIntent = false;
            if (inputRouter != null) inputRouter.SetBattingTurn(false);
            lastStatus = "Ball settled — adjudicate";
            RenderHud();
            SetState(flow.State);
        }

        private void HandleShotContact(ShotContactResult result)
        {
            if (ballTarget == null || flow.State != MatchFlowState.BallInFlight) return;
            for (int i = 0; fielders != null && i < fielders.Length; i++)
                if (fielders[i] != null) fielders[i].SetTarget(ballTarget);
            lastStatus = "Shot played";
            RenderHud();
        }

        private void HandleRunIntent(bool running) => runIntent = running;
        private void HandleScoreChanged(InningsSnapshot snapshot) { ScoreUpdated?.Invoke(snapshot); RenderHud(); }
        private void HandleInningsCompleted(InningsSnapshot snapshot) { lastStatus = snapshot.completionReason; RenderHud(); }

        private static int GetStrikeChangingRuns(DeliveryAdjudicationInput evidence, DeliveryOutcome outcome)
        {
            if (evidence.boundary != BoundaryResult.None)
                return evidence.boundary == BoundaryResult.Six ? 6 : 4;
            if (evidence.call == DeliveryCall.Wide) return evidence.completedRuns;
            if (evidence.runningExtraType == ExtraType.Bye || evidence.runningExtraType == ExtraType.LegBye)
                return evidence.runningExtraRuns > 0 ? evidence.runningExtraRuns : evidence.completedRuns;
            return evidence.completedRuns > 0 ? evidence.completedRuns : outcome.batterRuns;
        }

        private void SwapStrike()
        {
            string id = strikerId; strikerId = nonStrikerId; nonStrikerId = id;
            string name = strikerName; strikerName = nonStrikerName; nonStrikerName = name;
        }

        private void SetState(MatchFlowState state) => StateChanged?.Invoke(state);

        private void RenderHud()
        {
            if (hudPresenter == null || scoring == null) return;
            InningsSnapshot score = scoring.Snapshot;
            hudPresenter.Render(new MatchHudState
            {
                battingTeam = battingTeam, bowlingTeam = bowlingTeam,
                runs = score.runs, wickets = score.wickets, legalBalls = score.legalBalls,
                target = score.target, totalOvers = score.totalOvers,
                strikerName = strikerName, nonStrikerName = nonStrikerName, bowlerName = bowlerName,
                strikerRuns = scoring.GetBatterRuns(strikerId), strikerBalls = scoring.GetBatterBalls(strikerId),
                nonStrikerRuns = scoring.GetBatterRuns(nonStrikerId), nonStrikerBalls = scoring.GetBatterBalls(nonStrikerId),
                bowlerRuns = scoring.GetBowlerConcededRuns(bowlerId),
                bowlerWickets = scoring.GetBowlerWickets(bowlerId),
                bowlerLegalBalls = scoring.GetBowlerLegalBalls(bowlerId),
                statusMessage = lastStatus
            });
        }
    }
}