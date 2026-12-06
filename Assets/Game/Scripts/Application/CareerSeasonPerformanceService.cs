using System;
using IPLLegends.Persistence;
using IPLLegends.Players;

namespace IPLLegends.Application
{
    /// <summary>Restores and persists the career's shared season-wide performance ledger.</summary>
    public static class CareerSeasonPerformanceService
    {
        public static PlayerPerformanceLedger Restore(CareerSave career)
        {
            if (career == null) throw new ArgumentNullException(nameof(career));
            return PlayerPerformanceLedger.FromSnapshot(
                career.seasonPerformance ?? new PlayerPerformanceLedgerSnapshot());
        }

        public static void Persist(CareerSave career, PlayerPerformanceLedger seasonLedger,
            CareerSaveService saveService)
        {
            if (career == null) throw new ArgumentNullException(nameof(career));
            if (seasonLedger == null) throw new ArgumentNullException(nameof(seasonLedger));
            if (saveService == null) throw new ArgumentNullException(nameof(saveService));
            career.seasonPerformance = seasonLedger.ExportSnapshot();
            saveService.SaveCareer(career);
        }
    }
}