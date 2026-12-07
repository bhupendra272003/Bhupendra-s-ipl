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
        public int CompletedRuns { get; private set; }
        public RunningAttemptState AttemptState { get; private set; } = RunningAttemptState.Idle;
        public double AttemptStartedAt { get; private set; }
        public bool StrikerReachedOppositeEnd { get; private set; }
        public bool NonStrikerReachedOppositeEnd { get; private set; }

        public BatterRunningState(string strikerId, string nonStrikerId)
        {
            if (string.IsNullOrWhiteSpace(strikerId) || string.IsNullOrWhiteSpace(nonStrikerId) ||
                string.Equals(strikerId, nonStrikerId, StringComparison.Ordinal))
                throw new ArgumentException("Two different batter IDs are required.");
            StrikerId = strikerId;
            NonStrikerId = nonStrikerId;
        }

        public bool StartRun(double timestamp)
        {
            ValidateTime(timestamp);
            if (AttemptState == RunningAttemptState.Running) return false;
            AttemptState = RunningAttemptState.Running;
            AttemptStartedAt = timestamp;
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
                wicketBreak.deliveryId != deliveryId || double.IsNaN(wicketBreak.timestamp) ||
                double.IsInfinity(wicketBreak.timestamp) || wicketBreak.timestamp < 0)
                return Safe("No valid wicket-break evidence.", wicketBreak);

            string batterAtRisk = wicketBreak.attackedEnd == BattingEnd.Striker
                ? batters.StrikerId : batters.NonStrikerId;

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

            if (latestGrounding != null && latestGrounding.groundedBehindCrease)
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
        public string fielderId;
        public double controlTimestamp;
        public double groundContactTimestamp = double.PositiveInfinity;
        public bool controlled;
        public bool boundaryAlreadyReached;
    }

    public sealed class CatchDecision
    {
        public bool IsOut { get; internal set; }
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
            if (!evidence.controlled || string.IsNullOrWhiteSpace(evidence.fielderId) ||
                double.IsNaN(evidence.controlTimestamp) || double.IsInfinity(evidence.controlTimestamp) ||
                evidence.controlTimestamp < 0)
                return new CatchDecision { IsOut = false, Reason = "The fielder did not establish valid control." };
            if (double.IsNaN(evidence.groundContactTimestamp) ||
                evidence.groundContactTimestamp <= evidence.controlTimestamp)
                return new CatchDecision { IsOut = false, Reason = "The ball touched the ground before control was established." };
            return new CatchDecision { IsOut = true, FielderId = evidence.fielderId, Reason = "Clean catch completed before ground contact." };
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
    }
}