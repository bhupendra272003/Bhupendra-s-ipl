using System;
using System.Collections.Generic;

namespace IPLLegends.Rules
{
    public enum BattingEnd { Striker, NonStriker }
    public enum RunningAttemptState { Idle, Running, Completed, Cancelled }
    public enum FieldingAction { Approach, Collect, Relay, Throw, BreakWicket, Catch }

    [Serializable]
    public sealed class BatterRunningState
    {
        public string StrikerId { get; private set; }
        public string NonStrikerId { get; private set; }
        public string StrikerAtDeliveryStart { get; private set; }
        public string NonStrikerAtDeliveryStart { get; private set; }
        public int CompletedRuns { get; private set; }
        public RunningAttemptState AttemptState { get; private set; } = RunningAttemptState.Idle;
        public double AttemptStartedAt { get; private set; }
        /// <summary>Monotonic token identifying each distinct run attempt, even within one frame.</summary>
        public int AttemptSequence { get; private set; }
        public bool StrikerReachedOppositeEnd { get; private set; }
        public bool NonStrikerReachedOppositeEnd { get; private set; }

        public BatterRunningState(string strikerId, string nonStrikerId)
        {
            if (string.IsNullOrWhiteSpace(strikerId) || string.IsNullOrWhiteSpace(nonStrikerId) ||
                string.Equals(strikerId, nonStrikerId, StringComparison.Ordinal))
                throw new ArgumentException("Two different batter IDs are required.");
            StrikerId = strikerId;
            NonStrikerId = nonStrikerId;
            StrikerAtDeliveryStart = strikerId;
            NonStrikerAtDeliveryStart = nonStrikerId;
        }

        public bool StartRun(double timestamp)
        {
            ValidateTime(timestamp);
            if (AttemptState == RunningAttemptState.Running) return false;
            AttemptState = RunningAttemptState.Running;
            AttemptStartedAt = timestamp;
            unchecked { AttemptSequence++; }
            StrikerReachedOppositeEnd = false;
            NonStrikerReachedOppositeEnd = false;
            return true;
        }

        public bool RecordGrounding(string batterId, BattingEnd reachedEnd, double timestamp)
        {
            ValidateTime(timestamp);
            if (AttemptState != RunningAttemptState.Running || timestamp < AttemptStartedAt) return false;
            if (batterId == StrikerId && reachedEnd == BattingEnd.NonStriker)
                StrikerReachedOppositeEnd = true;
            else if (batterId == NonStrikerId && reachedEnd == BattingEnd.Striker)
                NonStrikerReachedOppositeEnd = true;
            else
                return false;

            if (StrikerReachedOppositeEnd && NonStrikerReachedOppositeEnd)
            {
                string previousStriker = StrikerId;
                StrikerId = NonStrikerId;
                NonStrikerId = previousStriker;
                CompletedRuns++;
                AttemptState = RunningAttemptState.Completed;
            }
            return true;
        }

        public bool ReplaceBatter(string dismissedBatterId, string replacementBatterId)
        {
            if (AttemptState == RunningAttemptState.Running)
                throw new InvalidOperationException("A running attempt must be resolved before replacing a batter.");
            if (string.IsNullOrWhiteSpace(dismissedBatterId) || string.IsNullOrWhiteSpace(replacementBatterId) ||
                string.Equals(dismissedBatterId, replacementBatterId, StringComparison.Ordinal) ||
                string.Equals(replacementBatterId, StrikerId, StringComparison.Ordinal) ||
                string.Equals(replacementBatterId, NonStrikerId, StringComparison.Ordinal))
                throw new ArgumentException("A distinct replacement batter ID is required.");
            if (StrikerId == dismissedBatterId) StrikerId = replacementBatterId;
            else if (NonStrikerId == dismissedBatterId) NonStrikerId = replacementBatterId;
            else throw new InvalidOperationException("The dismissed batter is not active in this running state.");
            StrikerAtDeliveryStart = StrikerId;
            NonStrikerAtDeliveryStart = NonStrikerId;
            return true;
        }

        public void SwapStrikeForOverEnd()
        {
            if (AttemptState == RunningAttemptState.Running)
                throw new InvalidOperationException("An active running attempt must be resolved before the over ends.");
            string previousStriker = StrikerId;
            StrikerId = NonStrikerId;
            NonStrikerId = previousStriker;
            if (AttemptState != RunningAttemptState.Running && CompletedRuns == 0)
            {
                StrikerAtDeliveryStart = StrikerId;
                NonStrikerAtDeliveryStart = NonStrikerId;
            }
        }

        public bool CancelRun()
        {
            if (AttemptState != RunningAttemptState.Running) return false;
            AttemptState = RunningAttemptState.Cancelled;
            StrikerReachedOppositeEnd = false;
            NonStrikerReachedOppositeEnd = false;
            return true;
        }

        public bool BeginNextRun(double timestamp)
        {
            if (AttemptState == RunningAttemptState.Running) return false;
            return StartRun(timestamp);
        }

        public void ResetForNextDelivery()
        {
            if (AttemptState == RunningAttemptState.Running)
                throw new InvalidOperationException("An active run must be completed or cancelled before the next delivery.");
            CompletedRuns = 0;
            AttemptState = RunningAttemptState.Idle;
            StrikerAtDeliveryStart = StrikerId;
            NonStrikerAtDeliveryStart = NonStrikerId;
            StrikerReachedOppositeEnd = false;
            NonStrikerReachedOppositeEnd = false;
        }

        private static void ValidateTime(double timestamp)
        {
            if (double.IsNaN(timestamp) || double.IsInfinity(timestamp) || timestamp < 0)
                throw new ArgumentOutOfRangeException(nameof(timestamp));
        }
    }

    [Serializable]
    public sealed class CreaseGroundingEvidence
    {
        public string deliveryId;
        public string batterId;
        public BattingEnd end;
        public double timestamp;
        public bool groundedBehindCrease;
    }

    [Serializable]
    public sealed class WicketBreakEvidence
    {
        public string deliveryId;
        public string fielderId;
        public BattingEnd attackedEnd;
        public double timestamp;
        public bool wicketActuallyBroken;
    }

    public sealed class RunOutDecision
    {
        public bool IsOut { get; internal set; }
        public string DismissedBatterId { get; internal set; }
        public string FielderId { get; internal set; }
        public BattingEnd AttackedEnd { get; internal set; }
        public string Reason { get; internal set; }
    }

    /// <summary>Resolves run-outs using same-delivery, end-specific, timestamped grounding evidence.</summary>
    public sealed class RunOutAdjudicationService
    {
        private readonly Dictionary<string, RunOutDecision> resolved = new Dictionary<string, RunOutDecision>();

        public RunOutDecision Resolve(string deliveryId, BatterRunningState batters,
            WicketBreakEvidence wicketBreak, IList<CreaseGroundingEvidence> groundingEvidence)
        {
            if (string.IsNullOrWhiteSpace(deliveryId)) throw new ArgumentException("Delivery ID is required.", nameof(deliveryId));
            if (batters == null) throw new ArgumentNullException(nameof(batters));
            if (resolved.TryGetValue(deliveryId, out RunOutDecision prior)) return prior;
            if (wicketBreak == null || !wicketBreak.wicketActuallyBroken ||
                wicketBreak.deliveryId != deliveryId || string.IsNullOrWhiteSpace(wicketBreak.fielderId) ||
                !Enum.IsDefined(typeof(BattingEnd), wicketBreak.attackedEnd) || double.IsNaN(wicketBreak.timestamp) ||
                double.IsInfinity(wicketBreak.timestamp) || wicketBreak.timestamp < 0)
                return Safe("No valid wicket-break evidence.", wicketBreak);

            if (!TryGetBatterAtRisk(batters, wicketBreak.attackedEnd, out string batterAtRisk))
                return Safe("No batter was approaching the attacked end when the wicket was broken.", wicketBreak);

            CreaseGroundingEvidence latestGrounding = null;
            if (groundingEvidence != null)
            {
                for (int i = 0; i < groundingEvidence.Count; i++)
                {
                    CreaseGroundingEvidence evidence = groundingEvidence[i];
                    if (evidence == null || evidence.deliveryId != deliveryId ||
                        evidence.batterId != batterAtRisk || evidence.end != wicketBreak.attackedEnd ||
                        double.IsNaN(evidence.timestamp) || double.IsInfinity(evidence.timestamp) ||
                        evidence.timestamp < 0 || evidence.timestamp > wicketBreak.timestamp)
                        continue;
                    if (latestGrounding == null || evidence.timestamp > latestGrounding.timestamp)
                        latestGrounding = evidence;
                }
            }

            if (latestGrounding == null)
                return Safe("No valid crease-state evidence was recorded at the attacked end.", wicketBreak);
            if (latestGrounding.timestamp == wicketBreak.timestamp)
                return Store(deliveryId, Safe("Crease and wicket-break evidence are simultaneous; the dismissal is not proven.", wicketBreak));
            if (latestGrounding.groundedBehindCrease)
                return Store(deliveryId, Safe("Batter was grounded at the attacked end when the wicket was broken.", wicketBreak));

            return Store(deliveryId, new RunOutDecision
            {
                IsOut = true,
                DismissedBatterId = batterAtRisk,
                FielderId = wicketBreak.fielderId,
                AttackedEnd = wicketBreak.attackedEnd,
                Reason = "Batter had not grounded at the attacked end when the wicket was broken."
            });
        }

        /// <summary>
        /// During a run, the striker moves toward the non-striker end and vice versa.
        /// A batter who has already grounded at the attacked end is no longer at risk there.
        /// Outside an active attempt, the current batting slots retain their normal end mapping.
        /// </summary>
        private static bool TryGetBatterAtRisk(BatterRunningState batters,
            BattingEnd attackedEnd, out string batterId)
        {
            batterId = null;
            if (batters.AttemptState == RunningAttemptState.Running)
            {
                // Keep evaluating the same runner even after first reaching the crease:
                // the latest timestamped grounding event (true or false) determines
                // whether they were actually safe at the instant the wicket broke.
                batterId = attackedEnd == BattingEnd.Striker
                    ? batters.NonStrikerId : batters.StrikerId;
            }
            else
            {
                batterId = attackedEnd == BattingEnd.Striker
                    ? batters.StrikerId : batters.NonStrikerId;
            }

            return !string.IsNullOrWhiteSpace(batterId);
        }

        private RunOutDecision Store(string id, RunOutDecision decision)
        {
            resolved.Add(id, decision);
            return decision;
        }

        private static RunOutDecision Safe(string reason, WicketBreakEvidence evidence) => new RunOutDecision
        {
            IsOut = false,
            FielderId = evidence == null ? null : evidence.fielderId,
            AttackedEnd = evidence == null ? BattingEnd.Striker : evidence.attackedEnd,
            Reason = reason
        };
    }

    [Serializable]
    public sealed class CatchEvidence
    {
        public string deliveryId;
        public string batterId;
        public string fielderId;
        public double controlTimestamp;
        public double groundContactTimestamp = double.PositiveInfinity;
        public bool controlled;
        public bool boundaryAlreadyReached;
    }

    public sealed class CatchDecision
    {
        public bool IsOut { get; internal set; }
        public string BatterId { get; internal set; }
        public string FielderId { get; internal set; }
        public string Reason { get; internal set; }
    }

    public static class CatchAdjudicationService
    {
        public static CatchDecision Resolve(string deliveryId, CatchEvidence evidence, DeliveryCall call)
        {
            if (string.IsNullOrWhiteSpace(deliveryId)) throw new ArgumentException("Delivery ID is required.", nameof(deliveryId));
            if (evidence == null || evidence.deliveryId != deliveryId)
                return new CatchDecision { IsOut = false, Reason = "Missing or stale catch evidence." };
            if (call != DeliveryCall.Fair)
                return new CatchDecision { IsOut = false, Reason = "A catch dismissal is not available on this delivery." };
            if (evidence.boundaryAlreadyReached)
                return new CatchDecision { IsOut = false, Reason = "The ball had already reached the boundary." };
            if (!evidence.controlled || string.IsNullOrWhiteSpace(evidence.fielderId) || string.IsNullOrWhiteSpace(evidence.batterId) ||
                double.IsNaN(evidence.controlTimestamp) || double.IsInfinity(evidence.controlTimestamp) ||
                evidence.controlTimestamp < 0)
                return new CatchDecision { IsOut = false, Reason = "The fielder did not establish valid control." };
            if (double.IsNaN(evidence.groundContactTimestamp) ||
                evidence.groundContactTimestamp <= evidence.controlTimestamp)
                return new CatchDecision { IsOut = false, Reason = "The ball touched the ground before control was established." };
            return new CatchDecision { IsOut = true, BatterId = evidence.batterId, FielderId = evidence.fielderId, Reason = "Clean catch completed before ground contact." };
        }
    }

    /// <summary>Delivery-scoped terminal guard shared by manual and AI evidence adapters.</summary>
    public sealed class DeliveryTerminalGuard
    {
        private readonly HashSet<string> terminalDeliveries = new HashSet<string>();

        public bool TryCommit(string deliveryId)
        {
            if (string.IsNullOrWhiteSpace(deliveryId)) throw new ArgumentException("Delivery ID is required.", nameof(deliveryId));
            return terminalDeliveries.Add(deliveryId);
        }

        public bool IsCommitted(string deliveryId) =>
            !string.IsNullOrWhiteSpace(deliveryId) && terminalDeliveries.Contains(deliveryId);

        public bool TryExecuteOnce(string deliveryId, Action commit)
        {
            if (string.IsNullOrWhiteSpace(deliveryId)) throw new ArgumentException("Delivery ID is required.", nameof(deliveryId));
            if (commit == null) throw new ArgumentNullException(nameof(commit));
            if (!terminalDeliveries.Add(deliveryId)) return false;
            try
            {
                commit();
                return true;
            }
            catch
            {
                terminalDeliveries.Remove(deliveryId);
                throw;
            }
        }
    }

    public sealed class FieldingDeliveryResult
    {
        public DeliveryOutcome Outcome { get; internal set; }
        public InningsSnapshot Snapshot { get; internal set; }
        public CatchDecision Catch { get; internal set; }
        public RunOutDecision RunOut { get; internal set; }
        public MatchSessionPhase? MatchPhase { get; internal set; }
    }

    /// <summary>
    /// Bridges physical evidence into the existing authoritative adjudicator and innings scorer.
    /// Physics/animation never mutates score directly.
    /// </summary>
    public sealed class FieldingDeliveryPipeline
    {
        private readonly DeliveryTerminalGuard terminalGuard;
        private readonly RunOutAdjudicationService runOutService;

        public FieldingDeliveryPipeline(DeliveryTerminalGuard terminalGuard = null,
            RunOutAdjudicationService runOutService = null)
        {
            this.terminalGuard = terminalGuard ?? new DeliveryTerminalGuard();
            this.runOutService = runOutService ?? new RunOutAdjudicationService();
        }

        public FieldingDeliveryResult ResolveAndRegister(string deliveryId,
            DeliveryAdjudicationInput input, CatchEvidence catchEvidence,
            BatterRunningState batters, WicketBreakEvidence wicketBreak,
            IList<CreaseGroundingEvidence> groundingEvidence,
            InningsScoringEngine scoringEngine)
        {
            if (scoringEngine == null) throw new ArgumentNullException(nameof(scoringEngine));
            FieldingDeliveryResult result = ResolveOutcome(deliveryId, input, catchEvidence,
                batters, wicketBreak, groundingEvidence);
            bool committed = terminalGuard.TryExecuteOnce(deliveryId,
                () => result.Snapshot = scoringEngine.RegisterDelivery(result.Outcome));
            if (!committed)
                throw new InvalidOperationException("This delivery already has a terminal result.");
            return result;
        }

        /// <summary>
        /// Commits a fielding-resolved delivery through the complete match session, including
        /// player performance accounting and the session's canonical delivery event.
        /// </summary>
        public FieldingDeliveryResult ResolveAndRegister(string deliveryId,
            DeliveryAdjudicationInput input, CatchEvidence catchEvidence,
            BatterRunningState batters, WicketBreakEvidence wicketBreak,
            IList<CreaseGroundingEvidence> groundingEvidence,
            MatchSessionCoordinator matchSession, string nonStrikerId)
        {
            if (matchSession == null) throw new ArgumentNullException(nameof(matchSession));
            FieldingDeliveryResult result = ResolveOutcome(deliveryId, input, catchEvidence,
                batters, wicketBreak, groundingEvidence);
            bool committed = terminalGuard.TryExecuteOnce(deliveryId,
                () => result.Snapshot = matchSession.RegisterDelivery(result.Outcome, nonStrikerId, deliveryId));
            if (!committed)
                throw new InvalidOperationException("This delivery already has a terminal result.");
            result.MatchPhase = matchSession.Phase;
            return result;
        }

        private FieldingDeliveryResult ResolveOutcome(string deliveryId,
            DeliveryAdjudicationInput input, CatchEvidence catchEvidence,
            BatterRunningState batters, WicketBreakEvidence wicketBreak,
            IList<CreaseGroundingEvidence> groundingEvidence)
        {
            if (string.IsNullOrWhiteSpace(deliveryId)) throw new ArgumentException("Delivery ID is required.", nameof(deliveryId));
            if (input == null) throw new ArgumentNullException(nameof(input));
            if (input.isWicket)
                throw new InvalidOperationException("Resolve fielding evidence before supplying a pre-existing dismissal.");

            CatchDecision catchDecision = CatchAdjudicationService.Resolve(deliveryId, catchEvidence, input.call);
            string activeStrikerId = batters == null ? input.strikerId : batters.StrikerAtDeliveryStart;
            if (catchDecision.IsOut && input.boundary != BoundaryResult.None)
                catchDecision = new CatchDecision { IsOut = false, Reason = "A completed boundary cannot be overwritten by a catch." };
            if (catchDecision.IsOut && catchDecision.BatterId != activeStrikerId)
                catchDecision = new CatchDecision { IsOut = false, Reason = "Catch evidence identifies a batter other than the striker." };

            RunOutDecision runOutDecision = null;
            if (!catchDecision.IsOut && input.boundary == BoundaryResult.None && batters != null)
                runOutDecision = runOutService.Resolve(deliveryId, batters, wicketBreak, groundingEvidence);

            // Copy the umpire input: adjudication must not mutate caller-owned delivery evidence.
            var adjudicationInput = new DeliveryAdjudicationInput
            {
                strikerId = batters == null ? input.strikerId : batters.StrikerAtDeliveryStart,
                bowlerId = input.bowlerId,
                batterRuns = input.batterRuns,
                completedRuns = input.boundary != BoundaryResult.None ? 0 :
                    (batters == null ? input.completedRuns : batters.CompletedRuns),
                runningExtraRuns = input.runningExtraRuns,
                runningExtraType = input.runningExtraType,
                call = input.call,
                boundary = input.boundary,
                isWicket = input.isWicket,
                wicketKind = input.wicketKind,
                dismissedPlayerId = input.dismissedPlayerId,
                fielderId = input.fielderId,
                assistFielderId = input.assistFielderId
            };

            if (catchDecision.IsOut)
            {
                adjudicationInput.isWicket = true;
                adjudicationInput.wicketKind = WicketKind.Caught;
                adjudicationInput.dismissedPlayerId = catchDecision.BatterId;
                adjudicationInput.fielderId = catchDecision.FielderId;
            }
            else if (runOutDecision != null && runOutDecision.IsOut)
            {
                adjudicationInput.isWicket = true;
                adjudicationInput.wicketKind = WicketKind.RunOut;
                adjudicationInput.dismissedPlayerId = runOutDecision.DismissedBatterId;
                adjudicationInput.fielderId = runOutDecision.FielderId;
            }

            return new FieldingDeliveryResult
            {
                Outcome = DeliveryAdjudicator.Adjudicate(adjudicationInput),
                Catch = catchDecision,
                RunOut = runOutDecision
            };
        }
    }
}