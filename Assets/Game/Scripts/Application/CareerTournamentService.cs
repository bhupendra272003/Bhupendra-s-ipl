using System;
using IPLLegends.Persistence;
using IPLLegends.Tournament;

namespace IPLLegends.Application
{
    /// <summary>Restores and persists the offline tournament state inside a career slot.</summary>
    public static class CareerTournamentService
    {
        public static TournamentService Restore(CareerSave career)
        {
            if (career == null) throw new ArgumentNullException(nameof(career));
            return TournamentService.FromSnapshot(career.tournament ?? new TournamentSnapshot());
        }

        public static void Persist(CareerSave career, TournamentService tournament,
            CareerSaveService saveService)
        {
            if (career == null) throw new ArgumentNullException(nameof(career));
            if (tournament == null) throw new ArgumentNullException(nameof(tournament));
            if (saveService == null) throw new ArgumentNullException(nameof(saveService));
            career.tournament = tournament.ExportSnapshot();
            saveService.SaveCareer(career);
        }
    }
}