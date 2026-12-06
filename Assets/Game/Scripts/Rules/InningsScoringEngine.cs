using System;
using System.Collections.Generic;

namespace IPLLegends.Rules
{
    /// <summary>
    /// Authoritative scoring/rules layer. Physics reports outcomes; this class alone
    /// updates innings totals, batter/bowler figures, legal balls and completion.
    /// </summary>
    public sealed class InningsScoringEngine
    {
        private sealed class BowlerFigures
        {
            public int legalBalls;
            public int conceded;
            public int wickets;
        }

        private readonly int totalOvers;
        private readonly int maxWickets;
        private readonly int maxBallsPerBowler;
        private readonly Dictionary<string, BowlerFigures> bowlers = new Dictionary<string, BowlerFigures>();
        private readonly Dictionary<string, int> batterRuns = new Dictionary<string, int>();
        private readonly Dictionary<string, int> batterBalls = new Dictionary<string, int>();
        private int target;
        private int runs;
        private int wickets;
        private int legalBalls;
        private bool complete;
        private string completionReason = string.Empty;

        public event Action<InningsSnapshot> ScoreChanged;
        public event Action<InningsSnapshot> InningsCompleted;

        public InningsScoringEngine(int inningsOvers, int maxWickets = 10, int targetRuns = 0)
        {
            if (inningsOvers != 5 && inningsOvers != 10 && inningsOvers != 20)
                throw new ArgumentOutOfRangeException(nameof(inningsOvers), "Only 5, 10 and 20 over formats are supported.");
            if (maxWickets < 1 || maxWickets > 10) throw new ArgumentOutOfRangeException(nameof(maxWickets));
            if (targetRuns < 0) throw new ArgumentOutOfRangeException(nameof(targetRuns));
            totalOvers = inningsOvers;
            maxWickets = Math.Min(10, maxWickets);
            this.maxWickets = maxWickets;
            maxBallsPerBowler = BowlingRules.GetMaxOversPerBowler(inningsOvers) * 6;
            target = targetRuns;
        }

        public InningsSnapshot Snapshot => new InningsSnapshot
        {
            runs = runs, wickets = wickets, legalBalls = legalBalls, totalOvers = totalOvers,
            target = target, isComplete = complete, completionReason = completionReason
        };

        public void SetTarget(int targetRuns)
        {
            if (targetRuns < 0) throw new ArgumentOutOfRangeException(nameof(targetRuns));
            if (legalBalls > 0 || runs > 0 || wickets > 0)
                throw new InvalidOperationException("Target must be set before the innings begins.");
            target = targetRuns;
        }

        public int GetBatterRuns(string playerId) => GetValue(batterRuns, playerId);
        public int GetBatterBalls(string playerId) => GetValue(batterBalls, playerId);
        public int GetBowlerLegalBalls(string playerId) => bowlers.TryGetValue(playerId, out var f) ? f.legalBalls : 0;
        public int GetBowlerConcededRuns(string playerId) => bowlers.TryGetValue(playerId, out var f) ? f.conceded : 0;
        public int GetBowlerWickets(string playerId) => bowlers.TryGetValue(playerId, out var f) ? f.wickets : 0;

        public InningsSnapshot RegisterDelivery(DeliveryOutcome outcome)
        {
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            if (complete) throw new InvalidOperationException("The innings is already complete.");
            outcome.Validate();

            BowlerFigures bowler = GetOrCreateBowler(outcome.bowlerId);
            if (bowler.legalBalls >= maxBallsPerBowler)
                throw new InvalidOperationException("Bowler has completed the maximum legal-ball quota and cannot bowl another delivery.");

            runs += outcome.TotalRuns;
            Add(batterRuns, outcome.strikerId, outcome.batterRuns);
            if (outcome.CountsAsBallFaced) Add(batterBalls, outcome.strikerId, 1);
            bowler.conceded += outcome.BowlerConcededRuns;

            if (outcome.IsLegalBall)
            {
                legalBalls++;
                bowler.legalBalls++;
            }

            if (outcome.isWicket)
            {
                wickets++;
                if (outcome.wicketKind != WicketKind.RunOut && outcome.wicketKind != WicketKind.RetiredOut)
                    bowler.wickets++;
            }

            if (target > 0 && runs >= target) Finish("Target reached");
            else if (wickets >= maxWickets) Finish("All out");
            else if (legalBalls >= totalOvers * 6) Finish("Overs completed");

            InningsSnapshot snapshot = Snapshot;
            ScoreChanged?.Invoke(snapshot);
            if (complete) InningsCompleted?.Invoke(snapshot);
            return snapshot;
        }

        private BowlerFigures GetOrCreateBowler(string id)
        {
            if (!bowlers.TryGetValue(id, out var figures))
            {
                figures = new BowlerFigures();
                bowlers.Add(id, figures);
            }
            return figures;
        }

        private void Finish(string reason)
        {
            if (complete) return;
            complete = true;
            completionReason = reason;
        }

        private static void Add(Dictionary<string, int> values, string key, int amount)
        {
            values.TryGetValue(key, out int current);
            values[key] = current + amount;
        }

        private static int GetValue(Dictionary<string, int> values, string key) =>
            !string.IsNullOrWhiteSpace(key) && values.TryGetValue(key, out int value) ? value : 0;
    }
}