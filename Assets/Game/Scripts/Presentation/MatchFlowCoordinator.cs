using System;
using System.Collections.Generic;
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
        [Header("Season fielding rules")]
        [SerializeField] private IPLSeasonRuleProfile seasonRuleProfile;
        [SerializeField] private M34FieldingPhaseInningsBridge fieldingPhaseBridge;

        private int activeInningsNumber = 1;
        private MatchSessionCoordinator matchSession;
        private MatchFlowSessionBridge sessionBridge;
        private readonly FieldingDeliveryPipeline fieldingPipeline = new FieldingDeliveryPipeline();
        private BatterRunningState activeFieldingBatters;
        private string pendingFieldingDismissedId;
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
        private int currentOverBowlerRuns;
        private string lastStatus = "Ready";
        private string activeDeliveryId;

        public string ActiveDeliveryId => activeDeliveryId;
        public int InningsOvers => inningsOvers;
        public int ActiveInningsNumber => activeInningsNumber;
        public int TargetRuns => matchSession != null ? matchSession.CurrentScore.target : 0;
        public MatchSessionPhase SessionPhase => matchSession != null ? matchSession.Phase : MatchSessionPhase.NotStarted;
        public MatchResult MatchResult => matchSession != null ? matchSession.Result : null;
        public string ActiveOverId => matchId + "|I" + activeInningsNumber + "|O" + ((matchSession != null ? matchSession.CurrentScore.legalBalls : 0) / 6 + 1);

        public MatchFlowState State => flow.State;
        public string ActiveStrikerId => strikerId;
        public string ActiveNonStrikerId => nonStrikerId;
        public string ActiveBowlerId => bowlerId;
        public InningsSnapshot Score => matchSession != null ? matchSession.CurrentScore : default;
        public PlayerPerformanceLedger Performance => performanceLedger;
        public bool RunIntent => runIntent;

        /// <summary>
        /// Configures the season fielding-phase bridge before the first delivery.
        /// The profile must match this scene's selected innings format.
        /// </summary>
        public bool ConfigureFieldingPhaseRules(IPLSeasonRuleProfile profile)
        {
            if (profile == null || matchSession == null || matchSession.CurrentScore.legalBalls != 0 ||
                activeInningsNumber != 1 || fieldingPhaseBridge == null)
                return false;

            seasonRuleProfile = profile;
            if (!fieldingPhaseBridge.Configure(profile, inningsOvers))
                return false;
            return fieldingPhaseBridge.BeginInnings(activeInningsNumber);
        }

        public event Action<MatchFlowState> StateChanged;
        public event Action<InningsSnapshot> ScoreUpdated;
        public event Action<DeliveryOutcome> DeliveryScored;
        public event Action<string> DeliveryReleased;

        private void Awake()
        {
            if (inningsOvers != 5 && inningsOvers != 10 && inningsOvers != 20) inningsOvers = 20;
            string normalizedMatchId = string.IsNullOrWhiteSpace(matchId) ? "match_01" : matchId;
            matchSession = new MatchSessionCoordinator(normalizedMatchId, battingTeam, bowlingTeam,
                battingTeam, inningsOvers, 10, performanceLedger);
            matchSession.Start();
            performanceLedger.RegisterBatterParticipation(strikerId, battingTeam);
            performanceLedger.RegisterBatterParticipation(nonStrikerId, battingTeam);
            performanceLedger.RegisterPlayerDisplayName(strikerId, battingTeam, strikerName);
            performanceLedger.RegisterPlayerDisplayName(nonStrikerId, battingTeam, nonStrikerName);
            performanceLedger.RegisterPlayerDisplayName(bowlerId, bowlingTeam, bowlerName);
            sessionBridge = new MatchFlowSessionBridge(flow, matchSession, fieldingPipeline);
            if (fieldingPhaseBridge == null) fieldingPhaseBridge = GetComponent<M34FieldingPhaseInningsBridge>();
            if (fieldingPhaseBridge != null && seasonRuleProfile != null &&
                fieldingPhaseBridge.Configure(seasonRuleProfile, inningsOvers))
                fieldingPhaseBridge.BeginInnings(activeInningsNumber);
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
            if (command == null || matchSession == null || matchSession.CurrentScore.isComplete ||
                matchSession.Phase != MatchSessionPhase.FirstInnings && matchSession.Phase != MatchSessionPhase.SecondInnings) return false;
            if (pendingBatterChange || pendingBowlerChange || flow.State != MatchFlowState.ReadyForDelivery) return false;
            if (string.IsNullOrWhiteSpace(strikerId) || string.IsNullOrWhiteSpace(nonStrikerId) ||
                string.IsNullOrWhiteSpace(bowlerId) || bowlingLauncher == null) return false;
            if (!BowlingRules.CanStartOver(inningsOvers, matchSession.GetBowlerLegalBalls(bowlerId) / 6)) return false;
            if (!flow.TryStartDelivery()) return false;
            activeDeliveryId = Guid.NewGuid().ToString("N");

            if (!bowlingLauncher.TryLaunch(command))
            {
                flow.CancelUnlaunchedDelivery();
                activeDeliveryId = null;
                lastStatus = "Unable to launch — check ball setup";
                RenderHud();
                SetState(flow.State);
                return false;
            }
            runIntent = false;
            if (inputRouter != null) inputRouter.SetBattingTurn(true);
            SetState(flow.State);
            DeliveryReleased?.Invoke(activeDeliveryId);
            return true;
        }

        /// <summary>Submit umpire/AI evidence only after BallSettled has fired.</summary>
        public InningsSnapshot SubmitAdjudication(DeliveryAdjudicationInput evidence)
        {
            ValidateAdjudicationRequest(evidence);
            if (evidence.isWicket && (evidence.wicketKind == WicketKind.Caught || evidence.wicketKind == WicketKind.RunOut))
                throw new InvalidOperationException("Caught and run-out dismissals must use SubmitFieldingAdjudication with fielding evidence.");
            if (evidence.isWicket && evidence.dismissedPlayerId != strikerId && evidence.dismissedPlayerId != nonStrikerId)
                throw new InvalidOperationException("The dismissed player must be one of the two active batters.");

            InningsSnapshot before = matchSession.CurrentScore;
            string commentaryStrikerId = strikerId;
            int previousBatterRuns = matchSession.GetBatterRuns(commentaryStrikerId);
            DeliveryOutcome outcome = DeliveryAdjudicator.Adjudicate(evidence);
            InningsSnapshot snapshot = scoring.RegisterDelivery(outcome);
            return CompleteAcceptedDelivery(evidence, outcome, before, commentaryStrikerId, previousBatterRuns, snapshot);
        }

        /// <summary>
        /// Submit timestamped catch/run-out/crease evidence through the same live HUD,
        /// commentary, player-ledger and match-flow path used by ordinary deliveries.
        /// </summary>
        public InningsSnapshot SubmitFieldingAdjudication(string deliveryId,
            DeliveryAdjudicationInput evidence, CatchEvidence catchEvidence,
            BatterRunningState batters, WicketBreakEvidence wicketBreak,
            IList<CreaseGroundingEvidence> groundingEvidence)
        {
            ValidateAdjudicationRequest(evidence);
            if (batters == null) throw new ArgumentNullException(nameof(batters));
            if (evidence.isWicket)
                throw new InvalidOperationException("Fielding dismissals must be resolved from evidence, not pre-filled on the input.");
            if (batters.StrikerAtDeliveryStart != strikerId ||
                batters.NonStrikerAtDeliveryStart != nonStrikerId)
                throw new InvalidOperationException("Running state must identify the active batters at the start of this delivery.");
            if (evidence.boundary != BoundaryResult.None && batters.CompletedRuns > 0)
                throw new InvalidOperationException("This rules profile does not combine a boundary award with separately completed running runs.");

            var fieldingEvidence = new DeliveryAdjudicationInput
            {
                strikerId = batters.StrikerAtDeliveryStart,
                bowlerId = evidence.bowlerId,
                batterRuns = evidence.batterRuns,
                completedRuns = batters.CompletedRuns,
                runningExtraRuns = evidence.runningExtraRuns,
                runningExtraType = evidence.runningExtraType,
                call = evidence.call,
                boundary = evidence.boundary,
                isWicket = false,
                wicketKind = WicketKind.None
            };

            InningsSnapshot before = scoring.Snapshot;
            string commentaryStrikerId = strikerId;
            int previousBatterRuns = scoring.GetBatterRuns(commentaryStrikerId);
            FieldingDeliveryResult fieldingResult = fieldingPipeline.ResolveAndRegister(
                deliveryId, fieldingEvidence, catchEvidence, batters, wicketBreak,
                groundingEvidence, matchSession, nonStrikerId);

            InningsSnapshot snapshot = CompleteAcceptedDelivery(fieldingEvidence,
                fieldingResult.Outcome, before, commentaryStrikerId, previousBatterRuns,
                fieldingResult.Snapshot);

            if (batters.AttemptState == RunningAttemptState.Running)
                batters.CancelRun();
            bool overEnded = OverProgress.HasOverCompleted(before.legalBalls, snapshot.legalBalls);
            if (!snapshot.isComplete && overEnded)
                batters.SwapStrikeForOverEnd();
            batters.ResetForNextDelivery();

            if (fieldingResult.Outcome.isWicket && !snapshot.isComplete)
            {
                activeFieldingBatters = batters;
                pendingFieldingDismissedId = fieldingResult.Outcome.dismissedPlayerId;
            }
            return snapshot;
        }

        private void ValidateAdjudicationRequest(DeliveryAdjudicationInput evidence)
        {
            if (flow.State != MatchFlowState.AwaitingAdjudication)
                throw new InvalidOperationException("Wait until the ball has settled before adjudicating.");
            if (evidence == null) throw new ArgumentNullException(nameof(evidence));
            if (evidence.strikerId != strikerId || evidence.bowlerId != bowlerId)
                throw new InvalidOperationException("Evidence player IDs must match the active striker and bowler.");
        }

        private InningsSnapshot CompleteAcceptedDelivery(DeliveryAdjudicationInput evidence,
            DeliveryOutcome outcome, InningsSnapshot before, string commentaryStrikerId,
            int previousBatterRuns, InningsSnapshot snapshot)
        {
            string commentaryStrikerName = outcome.isWicket && outcome.dismissedPlayerId == nonStrikerId
                ? nonStrikerName : strikerName;
            string commentaryBowlerName = bowlerName;
            currentOverBowlerRuns += outcome.BowlerConcededRuns;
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
            if (overEnded && currentOverLegalBalls == 6)
            {
                // MatchSessionCoordinator records completed overs and maiden figures centrally.
            }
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
                    batterBalls = matchSession.GetBatterBalls(commentaryStrikerId),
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
                currentOverBowlerRuns = 0;
            }

            if (battingContact != null) battingContact.ClearPendingShot();
            if (bowlingLauncher != null && !snapshot.isComplete) bowlingLauncher.ResetBall();
            runIntent = false;
            DeliveryScored?.Invoke(outcome);
            HandleScoreChanged(snapshot);
            SetState(flow.State);
            activeDeliveryId = null;
            return snapshot;
        }

        public bool SetNextBatter(string playerId, string displayName)
        {
            if (!pendingBatterChange || string.IsNullOrWhiteSpace(playerId) ||
                playerId == strikerId || playerId == nonStrikerId) return false;
            if (!string.IsNullOrWhiteSpace(pendingFieldingDismissedId))
            {
                if (activeFieldingBatters == null) return false;
                activeFieldingBatters.ReplaceBatter(pendingFieldingDismissedId, playerId);
                activeFieldingBatters = null;
                pendingFieldingDismissedId = null;
            }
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
            if (!BowlingRules.CanStartOver(inningsOvers, matchSession.GetBowlerLegalBalls(playerId) / 6)) return false;
            bowlerId = playerId; bowlerName = displayName;
            performanceLedger.RegisterPlayerDisplayName(playerId, bowlingTeam, displayName);
            pendingBowlerChange = false;
            if (!flow.CompleteBowlerChange()) return false;
            lastStatus = "Ready";
            RenderHud(); SetState(flow.State);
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
        private void HandleScoreChanged(InningsSnapshot snapshot)
        {
            if (fieldingPhaseBridge != null && fieldingPhaseBridge.IsInningsOpen)
                fieldingPhaseBridge.UpdateLegalBalls(activeInningsNumber, snapshot.legalBalls);
            ScoreUpdated?.Invoke(snapshot);
            if (snapshot.isComplete) HandleInningsCompleted(snapshot);
            RenderHud();
        }

        private void HandleInningsCompleted(InningsSnapshot snapshot)
        {
            lastStatus = snapshot.completionReason;
            if (fieldingPhaseBridge != null && fieldingPhaseBridge.IsInningsOpen)
                fieldingPhaseBridge.CompleteInnings(activeInningsNumber);
            RenderHud();
        }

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
                bowlerRuns = matchSession.GetBowlerConcededRuns(bowlerId),
                bowlerWickets = matchSession.GetBowlerWickets(bowlerId),
                bowlerLegalBalls = scoring.GetBowlerLegalBalls(bowlerId),
                statusMessage = lastStatus
            });
        }
    }
}