using System;
using System.Collections.Generic;

namespace IPLLegends.Players
{
    /// <summary>Unity-serializable, version-tolerant snapshot of a complete season performance ledger.</summary>
    [Serializable]
    public sealed class PlayerPerformanceLedgerSnapshot
    {
        public int snapshotVersion = 3;
        public string currentMatchId = string.Empty;
        public bool inningsOpen;
        public bool activeNotOutTrackingSafe = true;
        public List<PlayerPerformanceRecord> players = new List<PlayerPerformanceRecord>();
        public List<MatchPlayerPerformance> matchHistory = new List<MatchPlayerPerformance>();
        public List<string> inningsParticipants = new List<string>();
        public List<string> inningsBowlers = new List<string>();
        public List<string> inningsDismissed = new List<string>();
        public List<string> matchIds = new List<string>();
        public List<string> completedOverIds = new List<string>();
    }

    public sealed partial class PlayerPerformanceLedger
    {
        public PlayerPerformanceLedgerSnapshot ExportSnapshot()
        {
            var snapshot = new PlayerPerformanceLedgerSnapshot
            {
                currentMatchId = currentMatchId ?? string.Empty,
                inningsOpen = inningsOpen,
                activeNotOutTrackingSafe = canMarkNotOut
            };
            foreach (var item in players) snapshot.players.Add(Clone(item));
            foreach (var item in matchHistory) snapshot.matchHistory.Add(Clone(item));
            snapshot.inningsParticipants.AddRange(inningsParticipants);
            snapshot.inningsBowlers.AddRange(inningsBowlers);
            snapshot.inningsDismissed.AddRange(inningsDismissed);
            snapshot.matchIds.AddRange(matchIds);
            snapshot.completedOverIds.AddRange(completedOverIds);
            return snapshot;
        }

        public static PlayerPerformanceLedger FromSnapshot(PlayerPerformanceLedgerSnapshot snapshot)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (snapshot.snapshotVersion < 1) throw new ArgumentException("Performance snapshot version is invalid.", nameof(snapshot));
            if (snapshot.snapshotVersion > 3) throw new InvalidOperationException("Performance snapshot was created by a newer game version.");
            if (snapshot.snapshotVersion >= 2 && snapshot.inningsOpen && snapshot.inningsDismissed == null)
                throw new ArgumentException("An active version-2 snapshot must include its dismissed-player state.", nameof(snapshot));
            var ledger = new PlayerPerformanceLedger();
            var playerKeys = new HashSet<string>(StringComparer.Ordinal);
            if (snapshot.players != null)
            {
                foreach (var item in snapshot.players)
                {
                    if (item == null || string.IsNullOrWhiteSpace(item.playerId) || string.IsNullOrWhiteSpace(item.teamId))
                        throw new ArgumentException("Performance snapshot contains an invalid player row.", nameof(snapshot));
                    ValidateCounts(item.runs, item.ballsFaced, item.fours, item.sixes, item.dismissals, item.notOuts,
                        item.matches, item.battingInnings, item.bowlingInnings, item.legalBallsBowled, item.runsConceded,
                        item.wickets, item.wides, item.noBalls, item.dotBalls, item.maidens, item.catches,
                        item.runOuts, item.stumpings, item.fieldingAssists);
                    string key = item.playerId + "|" + item.teamId;
                    if (!playerKeys.Add(key)) throw new ArgumentException("Performance snapshot contains duplicate player/team rows.", nameof(snapshot));
                    ledger.players.Add(Clone(item));
                }
            }
            var matchKeys = new HashSet<string>(StringComparer.Ordinal);
            if (snapshot.matchHistory != null)
            {
                foreach (var item in snapshot.matchHistory)
                {
                    if (item == null || string.IsNullOrWhiteSpace(item.matchId) ||
                        string.IsNullOrWhiteSpace(item.playerId) || string.IsNullOrWhiteSpace(item.teamId))
                        throw new ArgumentException("Performance snapshot contains an invalid match row.", nameof(snapshot));
                    ValidateCounts(item.runs, item.ballsFaced, item.fours, item.sixes, item.dismissals, item.notOuts,
                        item.battingInnings, item.bowlingInnings, item.legalBallsBowled, item.runsConceded,
                        item.wickets, item.wides, item.noBalls, item.dotBalls, item.maidens, item.catches,
                        item.runOuts, item.stumpings, item.fieldingAssists);
                    string key = item.matchId + "|" + item.playerId + "|" + item.teamId;
                    if (!matchKeys.Add(key)) throw new ArgumentException("Performance snapshot contains duplicate match rows.", nameof(snapshot));
                    ledger.matchHistory.Add(Clone(item));
                }
            }
            if (snapshot.inningsParticipants != null)
                foreach (var id in snapshot.inningsParticipants)
                    if (!string.IsNullOrWhiteSpace(id) && !ledger.inningsParticipants.Contains(id)) ledger.inningsParticipants.Add(id);
            if (snapshot.inningsBowlers != null)
                foreach (var id in snapshot.inningsBowlers)
                    if (!string.IsNullOrWhiteSpace(id) && !ledger.inningsBowlers.Contains(id)) ledger.inningsBowlers.Add(id);
            if (snapshot.inningsDismissed != null)
                foreach (var id in snapshot.inningsDismissed)
                    if (!string.IsNullOrWhiteSpace(id) && !ledger.inningsDismissed.Contains(id)) ledger.inningsDismissed.Add(id);

            if (snapshot.matchIds != null && snapshot.matchIds.Count > 0)
            {
                foreach (var id in snapshot.matchIds)
                {
                    if (string.IsNullOrWhiteSpace(id) || ledger.matchIds.Contains(id))
                        throw new ArgumentException("Performance snapshot contains an invalid or duplicate match ID.", nameof(snapshot));
                    ledger.matchIds.Add(id);
                }
                foreach (var item in ledger.matchHistory)
                    if (!ledger.matchIds.Contains(item.matchId))
                        throw new ArgumentException("Performance snapshot match history references an unregistered match ID.", nameof(snapshot));
            }
            else
            {
                // Backward compatibility with snapshots written before explicit match-ID tracking.
                foreach (var item in ledger.matchHistory)
                    if (!ledger.matchIds.Contains(item.matchId)) ledger.matchIds.Add(item.matchId);
            }

            if (snapshot.completedOverIds != null)
            {
                foreach (var id in snapshot.completedOverIds)
                {
                    if (string.IsNullOrWhiteSpace(id) || ledger.completedOverIds.Contains(id))
                        throw new ArgumentException("Performance snapshot contains an invalid or duplicate completed-over ID.", nameof(snapshot));
                    ledger.completedOverIds.Add(id);
                }
            }

            ledger.currentMatchId = snapshot.currentMatchId ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(ledger.currentMatchId) && !ledger.matchIds.Contains(ledger.currentMatchId))
                ledger.matchIds.Add(ledger.currentMatchId);
            ledger.inningsOpen = snapshot.inningsOpen && !string.IsNullOrWhiteSpace(ledger.currentMatchId);
            // Version 1 did not record dismissals for the active innings. Avoid inventing not-outs
            // when resuming one of those legacy saves; the next innings resets this safety flag.
            ledger.canMarkNotOut = snapshot.snapshotVersion == 1 && ledger.inningsOpen
                ? false : snapshot.activeNotOutTrackingSafe;
            if (!ledger.inningsOpen)
            {
                ledger.inningsParticipants.Clear();
                ledger.inningsBowlers.Clear();
                ledger.inningsDismissed.Clear();
            }
            return ledger;
        }

        private static void ValidateCounts(params int[] values)
        {
            foreach (int value in values)
                if (value < 0) throw new ArgumentException("Performance snapshot contains a negative statistic.");
        }

        private static PlayerPerformanceRecord Clone(PlayerPerformanceRecord source)
        {
            return new PlayerPerformanceRecord
            {
                playerId = source.playerId, teamId = source.teamId, displayName = source.displayName,
                matches = source.matches, battingInnings = source.battingInnings, runs = source.runs,
                ballsFaced = source.ballsFaced, fours = source.fours, sixes = source.sixes,
                dismissals = source.dismissals, notOuts = source.notOuts, bowlingInnings = source.bowlingInnings,
                legalBallsBowled = source.legalBallsBowled, runsConceded = source.runsConceded,
                wickets = source.wickets, wides = source.wides, noBalls = source.noBalls,
                dotBalls = source.dotBalls, maidens = source.maidens, catches = source.catches,
                runOuts = source.runOuts, stumpings = source.stumpings, fieldingAssists = source.fieldingAssists
            };
        }

        private static MatchPlayerPerformance Clone(MatchPlayerPerformance source)
        {
            return new MatchPlayerPerformance
            {
                matchId = source.matchId, playerId = source.playerId, teamId = source.teamId,
                runs = source.runs, ballsFaced = source.ballsFaced, fours = source.fours, sixes = source.sixes,
                wickets = source.wickets, legalBallsBowled = source.legalBallsBowled, runsConceded = source.runsConceded,
                catches = source.catches, runOuts = source.runOuts, stumpings = source.stumpings,
                fieldingAssists = source.fieldingAssists, dismissals = source.dismissals, notOuts = source.notOuts,
                dotBalls = source.dotBalls, wides = source.wides, noBalls = source.noBalls, maidens = source.maidens,
                battingInnings = source.battingInnings, bowlingInnings = source.bowlingInnings,
                displayName = source.displayName
            };
        }
    }
}
