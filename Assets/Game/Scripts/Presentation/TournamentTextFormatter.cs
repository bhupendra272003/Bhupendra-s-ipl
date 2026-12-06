using System.Globalization;
using System.Text;
using IPLLegends.Tournament;

namespace IPLLegends.Presentation
{
    /// <summary>Deterministic text formatting for the offline tournament dashboard.</summary>
    public static class TournamentTextFormatter
    {
        public static string FormatPointsTable(TournamentService tournament)
        {
            if (tournament == null) return "No tournament loaded.";
            var builder = new StringBuilder();
            builder.AppendLine("POS  TEAM  P  W  L  T  NR  PTS  NRR    W/F");
            var rows = tournament.GetPointsTable();
            for (int i = 0; i < rows.Count; i++)
            {
                TournamentStanding row = rows[i];
                builder.Append(i + 1).Append("    ")
                    .Append(row.teamId).Append("    ")
                    .Append(row.played).Append("  ")
                    .Append(row.won).Append("  ")
                    .Append(row.lost).Append("  ")
                    .Append(row.tied).Append("  ")
                    .Append(row.noResults).Append("   ")
                    .Append(row.points).Append("   ")
                    .Append(row.NetRunRate.ToString("+0.000;-0.000;0.000", CultureInfo.InvariantCulture)).Append("  ")
                    .Append(row.WicketsPerFairBall.ToString("0.000", CultureInfo.InvariantCulture))
                    .AppendLine();
            }
            return builder.ToString().TrimEnd();
        }

        public static string FormatFixtures(TournamentService tournament)
        {
            if (tournament == null) return "No fixtures available.";
            var builder = new StringBuilder();
            foreach (TournamentFixture fixture in tournament.Fixtures)
            {
                builder.Append('[').Append(StageLabel(fixture.stage)).Append("] ")
                    .Append(fixture.fixtureId).Append("  ")
                    .Append(fixture.homeTeamId).Append(" vs ").Append(fixture.awayTeamId)
                    .Append("  —  ").Append(FixtureResultLabel(fixture))
                    .AppendLine();
            }
            return builder.Length == 0 ? "No fixtures available." : builder.ToString().TrimEnd();
        }

        public static string FormatPlayoffBracket(TournamentService tournament)
        {
            if (tournament == null) return "No tournament loaded.";
            TournamentSnapshot snapshot = tournament.ExportSnapshot();
            if (!snapshot.playoffsGenerated) return "Playoffs will be generated after all league fixtures are completed or marked no-result.";
            var builder = new StringBuilder();
            AppendPlayoff(builder, tournament, "Q1", "Qualifier 1");
            AppendPlayoff(builder, tournament, "ELIM", "Eliminator");
            AppendPlayoff(builder, tournament, "Q2", "Qualifier 2");
            AppendPlayoff(builder, tournament, "FINAL", "Final");
            return builder.ToString().TrimEnd();
        }

        public static string FormatChampion(TournamentService tournament)
        {
            if (tournament == null) return "Champion: —";
            return string.IsNullOrWhiteSpace(tournament.ChampionTeamId)
                ? "Champion: to be decided"
                : "Champion: " + tournament.ChampionTeamId;
        }

        private static void AppendPlayoff(StringBuilder builder, TournamentService tournament, string id, string label)
        {
            TournamentFixture fixture;
            try { fixture = tournament.GetFixture(id); }
            catch { builder.Append(label).Append(": waiting").AppendLine(); return; }
            builder.Append(label).Append(": ")
                .Append(string.IsNullOrWhiteSpace(fixture.homeTeamId) ? "TBD" : fixture.homeTeamId)
                .Append(" vs ")
                .Append(string.IsNullOrWhiteSpace(fixture.awayTeamId) ? "TBD" : fixture.awayTeamId)
                .Append(" — ").Append(FixtureResultLabel(fixture)).AppendLine();
        }

        private static string FixtureResultLabel(TournamentFixture fixture)
        {
            if (fixture.status == TournamentFixtureStatus.Scheduled) return "Scheduled";
            if (fixture.status == TournamentFixtureStatus.NoResult) return "No result";
            if (fixture.isTied)
                return fixture.superOverSeries != null && fixture.superOverSeries.status == SuperOverSeriesStatus.Abandoned
                    ? "Tied — Super Over abandoned"
                    : "Tied — awaiting tie-break";
            if (fixture.decidedByLeaguePosition)
                return "Resolved by league-table position | Winner: " + fixture.winnerTeamId;
            string resolution = fixture.decidedByLeaguePosition ? " (league-table fallback)" :
                fixture.superOverSeries != null ? " (Super Over)" : string.Empty;
            return fixture.homeRuns + "/" + BallsText(fixture.homeLegalBalls) +
                "  -  " + fixture.awayRuns + "/" + BallsText(fixture.awayLegalBalls) +
                "  | Winner: " + fixture.winnerTeamId + resolution;
        }

        private static string BallsText(int legalBalls) => (legalBalls / 6) + "." + (legalBalls % 6);

        private static string StageLabel(TournamentFixtureStage stage)
        {
            switch (stage)
            {
                case TournamentFixtureStage.Qualifier1: return "Q1";
                case TournamentFixtureStage.Eliminator: return "ELIM";
                case TournamentFixtureStage.Qualifier2: return "Q2";
                case TournamentFixtureStage.Final: return "FINAL";
                default: return "LEAGUE";
            }
        }
    }
}