using System;

namespace IPLLegends.Players
{
    /// <summary>Transparent role-weighted overall rating; attributes remain individually authoritative.</summary>
    public static class PlayerRatingCalculator
    {
        public static int Calculate(PlayerRecord player)
        {
            if (player == null || player.attributes == null) return 0;
            PlayerAttributes a = player.attributes;
            double rating;
            switch (player.role)
            {
                case PlayerRole.Batter:
                    rating = Weighted(a.batting, 0.30, a.technique, 0.20, a.timing, 0.20,
                        a.power, 0.10, a.temperament, 0.10, a.running, 0.10);
                    break;
                case PlayerRole.WicketKeeperBatter:
                    rating = Weighted(a.batting, 0.22, a.technique, 0.12, a.timing, 0.12,
                        a.power, 0.08, a.wicketKeeping, 0.26, a.catching, 0.10, a.fielding, 0.10);
                    break;
                case PlayerRole.AllRounder:
                    rating = Weighted(a.batting, 0.25, a.bowling, 0.25, a.technique, 0.10,
                        a.accuracy, 0.10, a.fielding, 0.10, a.temperament, 0.10, a.running, 0.10);
                    break;
                case PlayerRole.BowlingAllRounder:
                    rating = Weighted(a.bowling, 0.30, a.batting, 0.20, a.accuracy, 0.15,
                        (a.pace + a.spin) / 2, 0.10, a.fielding, 0.10, a.temperament, 0.15);
                    break;
                default:
                    rating = Weighted(a.bowling, 0.30, a.accuracy, 0.20, a.pace, 0.15,
                        (a.swing + a.spin) / 2, 0.10, a.fielding, 0.10, a.temperament, 0.15);
                    break;
            }
            return Math.Max(0, Math.Min(100, (int)Math.Round(rating)));
        }

        private static double Weighted(int a, double wa, int b, double wb, int c, double wc,
            int d, double wd, int e, double we, int f, double wf)
        {
            return a * wa + b * wb + c * wc + d * wd + e * we + f * wf;
        }

        private static double Weighted(int a, double wa, int b, double wb, int c, double wc,
            int d, double wd, int e, double we, int f, double wf, int g, double wg)
        {
            return Weighted(a, wa, b, wb, c, wc, d, wd, e, we, f, wf) + g * wg;
        }
    }
}