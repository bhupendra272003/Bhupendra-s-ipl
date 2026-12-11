using System;
using IPLLegends.Persistence;
using IPLLegends.Players;
using IPLLegends.Rules;

namespace IPLLegends.Tournament
{
    /// <summary>
    /// Persists tournament snapshots into the active local career after each recorded fixture result.
    /// Save failures are surfaced without pretending that disk persistence succeeded.
    /// </summary>
    public sealed class TournamentCareerAutosaveBridge : IDisposable
    {
        private readonly CareerSaveService saveService;
        private readonly CareerSave career;
        private readonly TournamentService tournament;
        private readonly TournamentMatchResultCoordinator matchCoordinator;
        private readonly PlayerPerformanceLedger seasonPerformanceLedger;
        private bool disposed;

        public bool LastSaveSucceeded { get; private set; }
        public string LastSaveError { get; private set; }
        public long LastSavedUtcTicks { get; private set; }

        public event Action SaveSucceeded;
        public event Action<Exception> SaveFailed;

        public TournamentCareerAutosaveBridge(CareerSaveService careerSaveService, CareerSave activeCareer,
            TournamentService tournamentService, TournamentMatchResultCoordinator matchResultCoordinator,
            PlayerPerformanceLedger sharedSeasonPerformanceLedger = null)
        {
            saveService = careerSaveService ?? throw new ArgumentNullException(nameof(careerSaveService));
            career = activeCareer ?? throw new ArgumentNullException(nameof(activeCareer));
            tournament = tournamentService ?? throw new ArgumentNullException(nameof(tournamentService));
            matchCoordinator = matchResultCoordinator ?? throw new ArgumentNullException(nameof(matchResultCoordinator));
            seasonPerformanceLedger = sharedSeasonPerformanceLedger;
            matchCoordinator.FixtureResultRecorded += OnFixtureResultRecorded;
        }

        /// <summary>Writes the current tournament snapshot into the career's atomic JSON save slot.</summary>
        public bool TrySaveNow()
        {
            ThrowIfDisposed();
            Exception failure = null;
            try
            {
                career.tournament = tournament.ExportSnapshot();
                if (career.careerRewardLedger == null)
                    career.careerRewardLedger = new TournamentRewardLedgerSnapshot();
                var careerRewards = TournamentRewardLedger.FromSnapshot(career.careerRewardLedger);
                careerRewards.MergeSnapshot(tournament.ExportRewardLedger());
                career.careerRewardLedger = careerRewards.ExportSnapshot();
                if (seasonPerformanceLedger != null)
                    career.seasonPerformance = seasonPerformanceLedger.ExportSnapshot();
                saveService.SaveCareer(career);
            }
            catch (Exception exception)
            {
                failure = exception;
            }

            if (failure != null)
            {
                LastSaveSucceeded = false;
                LastSaveError = failure.Message;
                SaveFailed?.Invoke(failure);
                return false;
            }

            LastSaveSucceeded = true;
            LastSaveError = null;
            LastSavedUtcTicks = DateTime.UtcNow.Ticks;
            SaveSucceeded?.Invoke();
            return true;
        }

        public void Dispose()
        {
            if (disposed) return;
            matchCoordinator.FixtureResultRecorded -= OnFixtureResultRecorded;
            disposed = true;
        }

        private void OnFixtureResultRecorded(TournamentFixture ignored)
        {
            TrySaveNow();
        }

        private void ThrowIfDisposed()
        {
            if (disposed) throw new ObjectDisposedException(nameof(TournamentCareerAutosaveBridge));
        }
    }
}