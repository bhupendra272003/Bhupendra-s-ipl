using System;
using IPLLegends.Rules;

namespace IPLLegends.Persistence
{
    /// <summary>
    /// Autosaves the active career after every canonical accepted delivery and when a match
    /// result is finalized/updated. It persists season performance plus the latest delivery
    /// and result metadata; it does not claim to checkpoint a fully resumable live innings.
    /// </summary>
    public sealed class MatchDeliveryCareerAutosaveBridge : IDisposable
    {
        private readonly CareerSaveService saveService;
        private readonly CareerSave career;
        private readonly MatchSessionCoordinator matchSession;
        private readonly IPLLegends.Players.PlayerPerformanceLedger performanceLedger;
        private bool disposed;

        public bool LastSaveSucceeded { get; private set; }
        public string LastSaveError { get; private set; }
        public long LastSavedUtcTicks { get; private set; }

        public event Action SaveSucceeded;
        public event Action<Exception> SaveFailed;

        public MatchDeliveryCareerAutosaveBridge(CareerSaveService careerSaveService,
            CareerSave activeCareer, MatchSessionCoordinator activeMatch)
        {
            saveService = careerSaveService ?? throw new ArgumentNullException(nameof(careerSaveService));
            career = activeCareer ?? throw new ArgumentNullException(nameof(activeCareer));
            matchSession = activeMatch ?? throw new ArgumentNullException(nameof(activeMatch));
            performanceLedger = matchSession.Performance;
            matchSession.DeliveryRegistered += HandleDeliveryRegistered;
            matchSession.MatchCompleted += HandleMatchCompleted;
            matchSession.MatchResultUpdated += HandleMatchResultUpdated;
        }

        public bool TrySaveNow()
        {
            ThrowIfDisposed();
            try
            {
                career.seasonPerformance = performanceLedger.ExportSnapshot();
                saveService.SaveCareer(career);
                LastSaveSucceeded = true;
                LastSaveError = null;
                LastSavedUtcTicks = DateTime.UtcNow.Ticks;
                PublishSaveSucceeded();
                return true;
            }
            catch (Exception exception)
            {
                LastSaveSucceeded = false;
                LastSaveError = exception.Message;
                PublishSaveFailed(exception);
                return false;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            matchSession.DeliveryRegistered -= HandleDeliveryRegistered;
            matchSession.MatchCompleted -= HandleMatchCompleted;
            matchSession.MatchResultUpdated -= HandleMatchResultUpdated;
            disposed = true;
        }

        private void HandleDeliveryRegistered(MatchDeliveryEvent delivery)
        {
            if (delivery == null) return;
            career.latestMatchDelivery = CloneDelivery(delivery);
            TrySaveNow();
        }

        private void HandleMatchCompleted(MatchResult result)
        {
            career.latestMatchResult = result;
            TrySaveNow();
        }

        private void HandleMatchResultUpdated(MatchResult result)
        {
            career.latestMatchResult = result;
            TrySaveNow();
        }

        private static MatchDeliveryEvent CloneDelivery(MatchDeliveryEvent source)
        {
            DeliveryOutcome outcome = source.outcome;
            return new MatchDeliveryEvent
            {
                matchId = source.matchId,
                deliveryId = source.deliveryId,
                inningsNumber = source.inningsNumber,
                battingTeamId = source.battingTeamId,
                bowlingTeamId = source.bowlingTeamId,
                outcome = outcome == null ? null : new DeliveryOutcome
                {
                    strikerId = outcome.strikerId,
                    bowlerId = outcome.bowlerId,
                    batterRuns = outcome.batterRuns,
                    extraRuns = outcome.extraRuns,
                    extraType = outcome.extraType,
                    isNoBall = outcome.isNoBall,
                    isWicket = outcome.isWicket,
                    wicketKind = outcome.wicketKind,
                    dismissedPlayerId = outcome.dismissedPlayerId,
                    fielderId = outcome.fielderId,
                    assistFielderId = outcome.assistFielderId
                },
                score = source.score,
                phase = source.phase
            };
        }

        private void PublishSaveSucceeded()
        {
            Action handlers = SaveSucceeded;
            if (handlers == null) return;
            foreach (Action handler in handlers.GetInvocationList())
            {
                try { handler(); }
                catch { /* A UI observer cannot turn a completed disk save into a failed save. */ }
            }
        }

        private void PublishSaveFailed(Exception exception)
        {
            Action<Exception> handlers = SaveFailed;
            if (handlers == null) return;
            foreach (Action<Exception> handler in handlers.GetInvocationList())
            {
                try { handler(exception); }
                catch { /* A failure observer cannot interrupt the remaining observers. */ }
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed) throw new ObjectDisposedException(nameof(MatchDeliveryCareerAutosaveBridge));
        }
    }
}
